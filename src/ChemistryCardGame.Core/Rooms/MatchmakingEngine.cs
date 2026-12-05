using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Rooms;

public sealed class MatchmakingTicket
{
    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public int Rating { get; }
    public string RankTier { get; }
    public DateTime EnqueuedAtUtc { get; }

    public MatchmakingTicket(Guid playerId, string displayName, string avatarKey, int rating, string rankTier, DateTime enqueuedAtUtc)
    {
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        Rating = rating;
        RankTier = rankTier;
        EnqueuedAtUtc = enqueuedAtUtc;
    }

    public int ComputeAllowedRange(DateTime utcNow, BalanceConfig config)
    {
        var waitedSeconds = Math.Max(0, (int)(utcNow - EnqueuedAtUtc).TotalSeconds);
        var steps = config.MatchmakingExpandIntervalSeconds > 0
            ? waitedSeconds / config.MatchmakingExpandIntervalSeconds
            : 0;
        var expanded = config.MatchmakingBaseRange + steps * config.MatchmakingExpandStep;
        return Math.Min(config.MatchmakingMaxRange, expanded);
    }
}

public sealed record MatchedPair(MatchmakingTicket Player1, MatchmakingTicket Player2, int RatingDifference);

/// <summary>
/// Thuật toán cốt lõi #4 (TV2): MatchmakingEngine O(Q log Q) ghép cặp theo Rating + mở rộng biên theo thời gian chờ.
/// Chống ghép trùng tài khoản và chống race condition khi hủy hàng đợi.
/// </summary>
public sealed class MatchmakingEngine
{
    private readonly List<MatchmakingTicket> _queue = new();
    private readonly BalanceConfig _config;
    private readonly object _sync = new();

    public MatchmakingEngine(BalanceConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public int QueueCount
    {
        get { lock (_sync) return _queue.Count; }
    }

    public MatchmakingTicket Enqueue(Guid playerId, string displayName, string avatarKey, int rating, string rankTier, DateTime utcNow)
    {
        lock (_sync)
        {
            if (_queue.Any(t => t.PlayerId == playerId))
                throw new RoomStateException("Tài khoản đã ở trong hàng đợi ghép trận.");

            var ticket = new MatchmakingTicket(playerId, displayName, avatarKey, rating, rankTier, utcNow);
            _queue.Add(ticket);
            return ticket;
        }
    }

    public bool Cancel(Guid playerId)
    {
        lock (_sync)
        {
            return _queue.RemoveAll(t => t.PlayerId == playerId) > 0;
        }
    }

    public MatchmakingTicket? GetTicket(Guid playerId)
    {
        lock (_sync)
        {
            return _queue.FirstOrDefault(t => t.PlayerId == playerId);
        }
    }

    public IReadOnlyList<MatchedPair> TryMatchPairs(DateTime utcNow)
    {
        lock (_sync)
        {
            if (_queue.Count < 2)
                return Array.Empty<MatchedPair>();

            // Sắp xếp theo Rating O(Q log Q) rồi tìm cặp gần nhất thỏa biên độ mở rộng của cả 2 người chơi
            var sorted = _queue
                .OrderBy(t => t.Rating)
                .ThenBy(t => t.EnqueuedAtUtc)
                .ToList();

            var used = new HashSet<Guid>();
            var pairs = new List<MatchedPair>();

            for (var i = 0; i < sorted.Count; i++)
            {
                var a = sorted[i];
                if (used.Contains(a.PlayerId))
                    continue;

                var rangeA = a.ComputeAllowedRange(utcNow, _config);
                MatchmakingTicket? bestPartner = null;
                var bestDiff = int.MaxValue;

                for (var j = i + 1; j < sorted.Count; j++)
                {
                    var b = sorted[j];
                    if (used.Contains(b.PlayerId) || b.PlayerId == a.PlayerId)
                        continue;

                    var diff = Math.Abs(a.Rating - b.Rating);
                    if (diff > _config.MatchmakingMaxRange)
                        break; // Vì danh sách đã sắp xếp theo Rating tăng dần

                    var rangeB = b.ComputeAllowedRange(utcNow, _config);
                    var allowed = Math.Max(rangeA, rangeB);
                    if (diff <= allowed && diff < bestDiff)
                    {
                        bestDiff = diff;
                        bestPartner = b;
                    }
                }

                if (bestPartner is not null)
                {
                    used.Add(a.PlayerId);
                    used.Add(bestPartner.PlayerId);
                    pairs.Add(new MatchedPair(a, bestPartner, bestDiff));
                }
            }

            if (used.Count > 0)
                _queue.RemoveAll(t => used.Contains(t.PlayerId));

            return pairs;
        }
    }
}
