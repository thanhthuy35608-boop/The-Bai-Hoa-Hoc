namespace ChemistryCardGame.Core.Common;

public sealed class RankTierThreshold
{
    public string Name { get; init; } = "Đồng III";
    public string Group { get; init; } = "Đồng";
    public int MinRating { get; init; }
    public int MinMatches { get; init; }
    public double MinWinRate { get; init; }
    public string ColorHex { get; init; } = "#cd7f32";
    public string Icon { get; init; } = "🥉";
}

public sealed class BalanceConfig
{
    public string SchemaVersion { get; init; } = "2.2.0";
    public int DefaultRating { get; init; } = 1000;
    public int EloKFactor { get; init; } = 32;
    public int MatchmakingBaseRange { get; init; } = 120;
    public int MatchmakingExpandStep { get; init; } = 60;
    public int MatchmakingExpandIntervalSeconds { get; init; } = 10;
    public int MatchmakingMaxRange { get; init; } = 800;
    public int RoomCodeLength { get; init; } = 6;
    public string RoomCodeAlphabet { get; init; } = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public int RoomExpireMinutes { get; init; } = 15;
    public int ReconnectGraceSeconds { get; init; } = 120;
    public int AiMaxThinkMs { get; init; } = 50;
    public List<RankTierThreshold> RankTiers { get; init; } =
    [
        new() { Name = "Đồng III",      Group = "Đồng",      MinRating = 0,    MinMatches = 0,  MinWinRate = 0,  ColorHex = "#cd7f32", Icon = "🥉" },
        new() { Name = "Đồng II",       Group = "Đồng",      MinRating = 950,  MinMatches = 0,  MinWinRate = 0,  ColorHex = "#d98c4a", Icon = "🥉" },
        new() { Name = "Đồng I",        Group = "Đồng",      MinRating = 1050, MinMatches = 1,  MinWinRate = 0,  ColorHex = "#e5a05e", Icon = "🥉" },
        new() { Name = "Bạc III",       Group = "Bạc",       MinRating = 1150, MinMatches = 3,  MinWinRate = 35, ColorHex = "#b0c4de", Icon = "🥈" },
        new() { Name = "Bạc II",        Group = "Bạc",       MinRating = 1230, MinMatches = 5,  MinWinRate = 40, ColorHex = "#c5d7ec", Icon = "🥈" },
        new() { Name = "Bạc I",         Group = "Bạc",       MinRating = 1310, MinMatches = 6,  MinWinRate = 42, ColorHex = "#dce8f7", Icon = "🥈" },
        new() { Name = "Vàng III",      Group = "Vàng",      MinRating = 1400, MinMatches = 8,  MinWinRate = 45, ColorHex = "#f5c542", Icon = "🥇" },
        new() { Name = "Vàng II",       Group = "Vàng",      MinRating = 1500, MinMatches = 10, MinWinRate = 48, ColorHex = "#ffd557", Icon = "🥇" },
        new() { Name = "Vàng I",        Group = "Vàng",      MinRating = 1600, MinMatches = 12, MinWinRate = 50, ColorHex = "#ffe47a", Icon = "🥇" },
        new() { Name = "Bạch Kim III",  Group = "Bạch Kim",  MinRating = 1700, MinMatches = 15, MinWinRate = 52, ColorHex = "#4de1d6", Icon = "💠" },
        new() { Name = "Bạch Kim II",   Group = "Bạch Kim",  MinRating = 1800, MinMatches = 18, MinWinRate = 54, ColorHex = "#6cf0e6", Icon = "💠" },
        new() { Name = "Bạch Kim I",    Group = "Bạch Kim",  MinRating = 1900, MinMatches = 20, MinWinRate = 55, ColorHex = "#8ffaf2", Icon = "💠" },
        new() { Name = "Kim Cương III", Group = "Kim Cương", MinRating = 2020, MinMatches = 25, MinWinRate = 58, ColorHex = "#70a8ff", Icon = "💎" },
        new() { Name = "Kim Cương II",  Group = "Kim Cương", MinRating = 2140, MinMatches = 30, MinWinRate = 60, ColorHex = "#8ec0ff", Icon = "💎" },
        new() { Name = "Kim Cương I",   Group = "Kim Cương", MinRating = 2260, MinMatches = 35, MinWinRate = 62, ColorHex = "#b3d6ff", Icon = "💎" },
        new() { Name = "Giáo Sư",       Group = "Giáo Sư",   MinRating = 2400, MinMatches = 40, MinWinRate = 65, ColorHex = "#d39bff", Icon = "👑" }
    ];

    public RankTierThreshold ResolveRankTierInfo(int rating, int matchesPlayed = 0, double winRatePct = 100.0)
    {
        var ordered = RankTiers.OrderBy(t => t.MinRating).ToList();
        var tier = ordered.FirstOrDefault() ?? new RankTierThreshold();
        foreach (var threshold in ordered)
        {
            if (rating >= threshold.MinRating && matchesPlayed >= threshold.MinMatches && winRatePct >= threshold.MinWinRate)
                tier = threshold;
        }
        return tier;
    }

    public string ResolveRankTier(int rating, int matchesPlayed = 0, double winRatePct = 100.0) =>
        ResolveRankTierInfo(rating, matchesPlayed, winRatePct).Name;

    public RankTierThreshold? GetNextTier(string currentTierName)
    {
        var ordered = RankTiers.OrderBy(t => t.MinRating).ToList();
        var idx = ordered.FindIndex(t => t.Name.Equals(currentTierName, StringComparison.OrdinalIgnoreCase));
        if (idx < 0 || idx + 1 >= ordered.Count)
            return null;
        return ordered[idx + 1];
    }

    public RankTierThreshold GetTierByName(string tierName) =>
        RankTiers.FirstOrDefault(t => t.Name.Equals(tierName, StringComparison.OrdinalIgnoreCase))
        ?? RankTiers.First();

    public static BalanceConfig Default() => new();
}
