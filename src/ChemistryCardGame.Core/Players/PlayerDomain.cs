using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Players;

public sealed class PlayerProfile
{
    public string DisplayName { get; private set; }
    public string AvatarKey { get; private set; }
    public PlayerRole Role { get; private set; }
    public string? SchoolName { get; private set; }
    public string? ClassName { get; private set; }
    public int? BirthYear { get; private set; }
    public string ActiveDeckId { get; private set; }
    public AudioSettingsDto AudioSettings { get; private set; }

    public PlayerProfile(
        string displayName,
        string avatarKey = "avatar-player",
        AudioSettingsDto? audioSettings = null,
        PlayerRole role = PlayerRole.Student,
        string? schoolName = null,
        string? className = null,
        int? birthYear = null,
        string activeDeckId = "StandardDeckV2_2")
    {
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Tên hiển thị không được rỗng.", nameof(displayName));

        DisplayName = displayName.Trim();
        AvatarKey = string.IsNullOrWhiteSpace(avatarKey) ? "avatar-player" : avatarKey.Trim();
        Role = role;
        SchoolName = NormalizeOptional(schoolName, 100);
        ClassName = NormalizeOptional(className, 30);
        BirthYear = birthYear;
        ActiveDeckId = string.IsNullOrWhiteSpace(activeDeckId) ? "StandardDeckV2_2" : activeDeckId.Trim();
        AudioSettings = audioSettings ?? new AudioSettingsDto(true, true, 0.35, 0.70, 1.0, false);
    }

    public void UpdateProfile(
        string displayName,
        string? avatarKey,
        PlayerRole? role = null,
        string? schoolName = null,
        string? className = null,
        int? birthYear = null,
        bool updateExtendedFields = false)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length < 2 || displayName.Trim().Length > 32)
            throw new MatchRuleViolationException("Tên hiển thị phải dài từ 2 đến 32 ký tự.");

        if (!string.IsNullOrWhiteSpace(avatarKey))
        {
            var trimmedAvatar = avatarKey.Trim();
            // Cho phép preset key, đường dẫn cục bộ /assets/... hoặc data URL ảnh nhỏ đã kiểm tra kích thước
            if (trimmedAvatar.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                if (trimmedAvatar.Length > 450_000)
                    throw new MatchRuleViolationException("Ảnh đại diện vượt quá dung lượng cho phép (tối đa ~300KB sau nén).");
                AvatarKey = trimmedAvatar;
            }
            else if (trimmedAvatar.Length <= 200)
            {
                AvatarKey = trimmedAvatar;
            }
            else
            {
                throw new MatchRuleViolationException("Định dạng ảnh đại diện không hợp lệ.");
            }
        }

        DisplayName = displayName.Trim();

        if (updateExtendedFields)
        {
            if (role.HasValue)
                Role = role.Value;

            if (schoolName is not null && schoolName.Trim().Length > 100)
                throw new MatchRuleViolationException("Tên trường học tối đa 100 ký tự.");
            if (className is not null && className.Trim().Length > 30)
                throw new MatchRuleViolationException("Tên lớp học tối đa 30 ký tự.");

            if (birthYear.HasValue)
            {
                var maxYear = DateTime.UtcNow.Year - 5;
                if (birthYear.Value < 1940 || birthYear.Value > maxYear)
                    throw new MatchRuleViolationException($"Năm sinh không hợp lệ (phải nằm trong khoảng 1940 – {maxYear}).");
            }

            SchoolName = NormalizeOptional(schoolName, 100);
            ClassName = NormalizeOptional(className, 30);
            BirthYear = birthYear;
        }
    }

    public void SetActiveDeck(string deckId)
    {
        if (string.IsNullOrWhiteSpace(deckId))
            throw new InvalidDeckException("Mã bộ bài không hợp lệ.");
        ActiveDeckId = deckId.Trim();
    }

    public void UpdateAudioSettings(AudioSettingsDto settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        AudioSettings = new AudioSettingsDto(
            settings.BgmEnabled,
            settings.SfxEnabled,
            Math.Clamp(settings.BgmVolume, 0.0, 1.0),
            Math.Clamp(settings.SfxVolume, 0.0, 1.0),
            Math.Clamp(settings.MasterVolume, 0.0, 1.0),
            settings.MasterMuted);
    }

    private static string? NormalizeOptional(string? value, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var t = value.Trim();
        return t.Length <= maxLen ? t : t[..maxLen];
    }
}

/// <summary>
/// Cấp bậc người chơi (chỉ dùng ghép trận & thành tích; tuyệt đối không cộng ATK/DEF/LP).
/// Ngưỡng điểm, số trận và tỷ lệ thắng đọc tập trung từ BalanceConfig.
/// </summary>
public sealed class PlayerRank
{
    public int Rating { get; private set; }
    public string RankTier { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public PlayerRank(int rating, string rankTier, DateTime updatedAtUtc)
    {
        Rating = Math.Max(0, rating);
        RankTier = string.IsNullOrWhiteSpace(rankTier) ? "Đồng III" : rankTier;
        UpdatedAtUtc = updatedAtUtc;
    }

    public int ApplyEloMatchResult(
        int opponentRating,
        double actualScore,
        BalanceConfig balance,
        DateTime utcNow,
        int rankedMatchesPlayed = 1,
        double rankedWinRatePct = 100.0)
    {
        var expectedScore = 1.0 / (1.0 + Math.Pow(10.0, (opponentRating - Rating) / 400.0));
        var delta = (int)Math.Round(balance.EloKFactor * (actualScore - expectedScore));
        Rating = Math.Max(0, Rating + delta);
        RankTier = balance.ResolveRankTier(Rating, rankedMatchesPlayed, rankedWinRatePct);
        UpdatedAtUtc = utcNow;
        return delta;
    }
}

public sealed class PlayerStats
{
    public int MatchesPlayed { get; private set; }
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Draws { get; private set; }
    public int RankedMatchesPlayed { get; private set; }
    public int RankedWins { get; private set; }
    public int RankedLosses { get; private set; }
    public int RankedDraws { get; private set; }
    public int AiMatchesPlayed { get; private set; }
    public int AiWins { get; private set; }
    public int AiLosses { get; private set; }
    public int CurrentWinStreak { get; private set; }
    public int BestWinStreak { get; private set; }
    public int ChallengesCorrect { get; private set; }
    public int ChallengesTotal { get; private set; }

    public double OverallWinRatePct => MatchesPlayed > 0 ? Math.Round((double)Wins / MatchesPlayed * 100.0, 1) : 0.0;
    public double RankedWinRatePct => RankedMatchesPlayed > 0 ? Math.Round((double)RankedWins / RankedMatchesPlayed * 100.0, 1) : 0.0;

    public PlayerStats(
        int matchesPlayed = 0, int wins = 0, int losses = 0, int draws = 0,
        int challengesCorrect = 0, int challengesTotal = 0,
        int rankedMatchesPlayed = 0, int rankedWins = 0, int rankedLosses = 0, int rankedDraws = 0,
        int aiMatchesPlayed = 0, int aiWins = 0, int aiLosses = 0,
        int currentWinStreak = 0, int bestWinStreak = 0)
    {
        MatchesPlayed = Math.Max(0, matchesPlayed);
        Wins = Math.Max(0, wins);
        Losses = Math.Max(0, losses);
        Draws = Math.Max(0, draws);
        ChallengesCorrect = Math.Max(0, challengesCorrect);
        ChallengesTotal = Math.Max(0, challengesTotal);
        RankedMatchesPlayed = Math.Max(0, rankedMatchesPlayed);
        RankedWins = Math.Max(0, rankedWins);
        RankedLosses = Math.Max(0, rankedLosses);
        RankedDraws = Math.Max(0, rankedDraws);
        AiMatchesPlayed = Math.Max(0, aiMatchesPlayed);
        AiWins = Math.Max(0, aiWins);
        AiLosses = Math.Max(0, aiLosses);
        CurrentWinStreak = Math.Max(0, currentWinStreak);
        BestWinStreak = Math.Max(0, bestWinStreak);
    }

    public void RecordMatchOutcome(bool? won, MatchMode mode = MatchMode.QuickMatch)
    {
        MatchesPlayed++;
        if (won is true) Wins++;
        else if (won is false) Losses++;
        else Draws++;

        if (mode is MatchMode.QuickMatch or MatchMode.PrivateRoom)
        {
            RankedMatchesPlayed++;
            if (won is true)
            {
                RankedWins++;
                CurrentWinStreak++;
                if (CurrentWinStreak > BestWinStreak)
                    BestWinStreak = CurrentWinStreak;
            }
            else if (won is false)
            {
                RankedLosses++;
                CurrentWinStreak = 0;
            }
            else
            {
                RankedDraws++;
            }
        }
        else
        {
            AiMatchesPlayed++;
            if (won is true) AiWins++;
            else if (won is false) AiLosses++;
        }
    }

    public void RecordChallengeAnswer(bool isCorrect)
    {
        ChallengesTotal++;
        if (isCorrect) ChallengesCorrect++;
    }
}

/// <summary>
/// Thực thể gốc Tài khoản Người chơi (Composition sở hữu Profile, Rank, Stats).
/// </summary>
public sealed class PlayerAccount
{
    public Guid PlayerId { get; }
    public string Username { get; }
    public string PasswordHash { get; }
    public DateTime CreatedAtUtc { get; }
    public DateTime LastSeenAtUtc { get; private set; }
    public PlayerPresenceStatus PresenceStatus { get; private set; }

    public PlayerProfile Profile { get; }
    public PlayerRank Rank { get; }
    public PlayerStats Stats { get; }

    public PlayerAccount(
        Guid playerId,
        string username,
        string passwordHash,
        string displayName,
        DateTime createdAtUtc,
        BalanceConfig balance,
        string avatarKey = "avatar-player",
        PlayerProfile? profile = null,
        PlayerRank? rank = null,
        PlayerStats? stats = null)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username không được rỗng.", nameof(username));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("PasswordHash không được rỗng.", nameof(passwordHash));

        PlayerId = playerId == Guid.Empty ? Guid.NewGuid() : playerId;
        Username = username.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
        LastSeenAtUtc = createdAtUtc;
        PresenceStatus = PlayerPresenceStatus.Online;

        Profile = profile ?? new PlayerProfile(displayName, avatarKey);
        Rank = rank ?? new PlayerRank(balance.DefaultRating, balance.ResolveRankTier(balance.DefaultRating), createdAtUtc);
        Stats = stats ?? new PlayerStats();
    }

    public void SetPresence(PlayerPresenceStatus status, DateTime utcNow)
    {
        PresenceStatus = status;
        LastSeenAtUtc = utcNow;
    }

    public PlayerProfileDto ToProfileDto(BalanceConfig? balance = null, int unlockedCompounds = 0, int totalCompounds = 188)
    {
        var tierInfo = balance?.GetTierByName(Rank.RankTier);
        var nextTier = balance?.GetNextTier(Rank.RankTier);

        return new PlayerProfileDto(
            PlayerId,
            Username,
            Profile.DisplayName,
            Profile.AvatarKey,
            Rank.Rating,
            Rank.RankTier,
            Stats.MatchesPlayed,
            Stats.Wins,
            Stats.Losses,
            Stats.Draws,
            Stats.ChallengesCorrect,
            Stats.ChallengesTotal,
            Profile.AudioSettings,
            Profile.Role,
            Profile.SchoolName,
            Profile.ClassName,
            Profile.BirthYear,
            Profile.ActiveDeckId,
            Stats.RankedMatchesPlayed,
            Stats.RankedWins,
            Stats.RankedLosses,
            Stats.RankedDraws,
            Stats.AiMatchesPlayed,
            Stats.AiWins,
            Stats.AiLosses,
            Stats.CurrentWinStreak,
            Stats.BestWinStreak,
            unlockedCompounds,
            totalCompounds,
            tierInfo?.Icon ?? "🥉",
            tierInfo?.ColorHex ?? "#cd7f32",
            nextTier?.Name,
            nextTier?.MinRating);
    }
}
