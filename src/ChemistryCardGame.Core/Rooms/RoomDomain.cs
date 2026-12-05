using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Rooms;

/// <summary>
/// Value Object mã phòng 6 ký tự dễ đọc (loại bỏ O/0/I/1 tránh nhầm lẫn).
/// </summary>
public readonly record struct RoomCode
{
    public string Value { get; }

    public RoomCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new RoomStateException("Mã phòng không được để trống.");
        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length < 4 || normalized.Length > 10)
            throw new RoomStateException("Độ dài mã phòng không hợp lệ.");
        Value = normalized;
    }

    public static RoomCode Generate(IRandomProvider random, BalanceConfig config)
    {
        var alphabet = config.RoomCodeAlphabet;
        var chars = new char[config.RoomCodeLength];
        for (var i = 0; i < chars.Length; i++)
            chars[i] = alphabet[random.NextInt(0, alphabet.Length)];
        return new RoomCode(new string(chars));
    }

    public override string ToString() => Value;
}

public sealed class RoomParticipant
{
    public Guid PlayerId { get; }
    public string DisplayName { get; }
    public string AvatarKey { get; }
    public int Rating { get; }
    public string RankTier { get; }
    public string SelectedDeckId { get; internal set; }
    public bool IsHost { get; internal set; }
    public bool IsReady { get; internal set; }
    public bool IsConnected { get; internal set; } = true;

    public RoomParticipant(
        Guid playerId,
        string displayName,
        string avatarKey,
        int rating,
        string rankTier,
        bool isHost,
        string selectedDeckId = "StandardDeckV2_2")
    {
        PlayerId = playerId;
        DisplayName = displayName;
        AvatarKey = avatarKey;
        Rating = rating;
        RankTier = rankTier;
        IsHost = isHost;
        SelectedDeckId = string.IsNullOrWhiteSpace(selectedDeckId) ? "StandardDeckV2_2" : selectedDeckId;
    }

    public RoomPlayerDto ToDto() => new(PlayerId, DisplayName, AvatarKey, Rating, RankTier, IsHost, IsReady, IsConnected, SelectedDeckId);
}

/// <summary>
/// State Machine vòng đời phòng đấu riêng & phòng ghép trận (TV2):
/// Waiting → Ready → Playing → Completed / Expired.
/// Hỗ trợ cấu hình thời gian tổng trận (0 = không giới hạn) & thời gian lượt (30/60/90/120s) đồng thuận 2 phía.
/// </summary>
public sealed class MatchRoom
{
    private readonly List<RoomParticipant> _participants = new();

    public Guid RoomId { get; }
    public RoomCode Code { get; }
    public RoomStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime ExpiresAtUtc { get; }
    public Guid? MatchId { get; private set; }
    public int MatchTimeLimitSeconds { get; private set; }
    public int TurnTimeLimitSeconds { get; private set; } = 60;
    public IReadOnlyList<RoomParticipant> Participants => _participants;

    public MatchRoom(
        Guid roomId,
        RoomCode code,
        RoomParticipant host,
        DateTime createdAtUtc,
        TimeSpan ttl,
        int matchTimeLimitSeconds = 0,
        int turnTimeLimitSeconds = 60)
    {
        RoomId = roomId == Guid.Empty ? Guid.NewGuid() : roomId;
        Code = code;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = createdAtUtc.Add(ttl);
        MatchTimeLimitSeconds = matchTimeLimitSeconds <= 0 ? 0 : Math.Clamp(matchTimeLimitSeconds, 300, 7200);
        TurnTimeLimitSeconds = Math.Clamp(turnTimeLimitSeconds <= 0 ? 60 : turnTimeLimitSeconds, 15, 300);
        Status = RoomStatus.Waiting;
        _participants.Add(host ?? throw new ArgumentNullException(nameof(host)));
    }

    public bool IsExpired(DateTime utcNow) =>
        Status is RoomStatus.Waiting or RoomStatus.Ready && utcNow >= ExpiresAtUtc;

    public void CheckExpiration(DateTime utcNow)
    {
        if (IsExpired(utcNow))
            Status = RoomStatus.Expired;
    }

    public void UpdateTimeConfig(Guid requesterPlayerId, int matchTimeLimitSeconds, int turnTimeLimitSeconds, DateTime utcNow)
    {
        CheckExpiration(utcNow);
        if (Status is RoomStatus.Playing or RoomStatus.Completed or RoomStatus.Expired)
            throw new RoomStateException("Chỉ có thể chỉnh thời gian thi đấu trước khi trận bắt đầu.");

        var requester = _participants.FirstOrDefault(p => p.PlayerId == requesterPlayerId)
            ?? throw new UnauthorizedMatchActionException("Người chơi không thuộc phòng này.");
        if (!requester.IsHost)
            throw new UnauthorizedMatchActionException("Chỉ chủ phòng mới có quyền thay đổi cấu hình thời gian trận đấu.");

        MatchTimeLimitSeconds = matchTimeLimitSeconds <= 0 ? 0 : Math.Clamp(matchTimeLimitSeconds, 300, 7200);
        TurnTimeLimitSeconds = Math.Clamp(turnTimeLimitSeconds <= 0 ? 60 : turnTimeLimitSeconds, 15, 300);

        // Reset trạng thái Ready để cả 2 người chơi cùng xác nhận cấu hình thời gian mới
        foreach (var p in _participants)
            p.IsReady = false;
    }

    public void UpdateParticipantDeck(Guid playerId, string deckId)
    {
        var participant = _participants.FirstOrDefault(p => p.PlayerId == playerId);
        if (participant is not null && !string.IsNullOrWhiteSpace(deckId))
            participant.SelectedDeckId = deckId.Trim();
    }

    public void Join(RoomParticipant player, DateTime utcNow)
    {
        CheckExpiration(utcNow);

        if (Status == RoomStatus.Expired)
            throw new RoomStateException("Mã phòng đã hết hạn.");
        if (Status is RoomStatus.Playing or RoomStatus.Completed)
            throw new RoomStateException("Phòng đã bắt đầu trận hoặc đã kết thúc.");
        if (_participants.Any(p => p.PlayerId == player.PlayerId))
            throw new RoomStateException("Bạn đã ở trong phòng này rồi.");
        if (_participants.Count >= 2)
            throw new RoomStateException("Phòng đã đủ 2 người chơi.");

        _participants.Add(player);
        Status = RoomStatus.Ready;
    }

    public void SetReady(Guid playerId, bool isReady, DateTime utcNow)
    {
        CheckExpiration(utcNow);

        if (Status == RoomStatus.Expired)
            throw new RoomStateException("Phòng đã hết hạn.");
        if (Status is RoomStatus.Playing or RoomStatus.Completed)
            throw new RoomStateException("Không thể thay đổi trạng thái Ready khi trận đang diễn ra hoặc đã xong.");

        var participant = _participants.FirstOrDefault(p => p.PlayerId == playerId)
            ?? throw new UnauthorizedMatchActionException("Người chơi không thuộc phòng này.");

        participant.IsReady = isReady;
    }

    public bool CanStartMatch(DateTime utcNow)
    {
        CheckExpiration(utcNow);
        return Status == RoomStatus.Ready
            && _participants.Count == 2
            && _participants.All(p => p.IsReady);
    }

    public void MarkPlaying(Guid matchId, DateTime utcNow)
    {
        if (!CanStartMatch(utcNow))
            throw new RoomStateException("Cả 2 người chơi phải vào phòng và bấm Sẵn sàng trước khi bắt đầu.");
        MatchId = matchId;
        Status = RoomStatus.Playing;
    }

    public void MarkCompleted()
    {
        if (Status == RoomStatus.Playing)
            Status = RoomStatus.Completed;
    }

    public void Leave(Guid playerId)
    {
        if (Status == RoomStatus.Playing)
            throw new RoomStateException("Không thể rời phòng chờ khi trận đấu đang diễn ra (hãy dùng Đầu hàng trong trận).");

        var removed = _participants.RemoveAll(p => p.PlayerId == playerId);
        if (removed == 0)
            return;

        if (_participants.Count == 0)
        {
            Status = RoomStatus.Expired;
            return;
        }

        if (!_participants.Any(p => p.IsHost))
            _participants[0].IsHost = true;

        foreach (var p in _participants)
            p.IsReady = false;

        Status = RoomStatus.Waiting;
    }

    public RoomSnapshotDto ToSnapshotDto() => new(
        RoomId,
        Code.Value,
        Status,
        CreatedAtUtc,
        ExpiresAtUtc,
        MatchId,
        _participants.Select(p => p.ToDto()).ToList(),
        MatchTimeLimitSeconds,
        TurnTimeLimitSeconds);
}
