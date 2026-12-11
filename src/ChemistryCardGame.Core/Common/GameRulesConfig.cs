namespace ChemistryCardGame.Core.Common;

public sealed class GameRulesConfig
{
    public string SchemaVersion { get; init; } = "2.2.0";
    public int StartingLp { get; init; } = 4000;
    public int MaxLp { get; init; } = 5000;
    public int MinLp { get; init; } = 0;
    public int StartingHandSize { get; init; } = 5;
    public int MaxHandSize { get; init; } = 5;
    /// <summary>0 = không giới hạn tổng thời gian trận đấu; > 0 = số giây giới hạn trận đấu.</summary>
    public int MaxMatchDurationSeconds { get; init; } = 0;
    public int TurnTimeLimitSeconds { get; init; } = 60;
    public int ChallengeTimeLimitSeconds { get; init; } = 20;
    public int ChallengeCorrectRewardLp { get; init; } = 300;
    public int MaxChallengesPerTurn { get; init; } = 1;
    public int MaxChallengesPerMatch { get; init; } = 5;
    public int MaxElementFieldSlots { get; init; } = 5;
    public int MaxSpellTrapSlots { get; init; } = 2;
    public int MaxAttacksPerTurn { get; init; } = 1;
    public int MaxNormalElementPlaysPerTurn { get; init; } = 1;
    public int MaxSpellOrTrapPlaysPerTurn { get; init; } = 1;
    public int MaxPositionChangesPerCardPerTurn { get; init; } = 1;
    public bool AllowFirstTurnDraw { get; init; } = false;
    public bool AllowFirstTurnAttack { get; init; } = false;
    public int DiluteAcidDamageLp { get; init; } = 300;
    public string DiluteAcidMode { get; init; } = "DamageLp";
    public string SynthesisMaterialSource { get; init; } = "HandOrField";
    public int SodiumDirectAttackBonusLp { get; init; } = 300;
    public int OxygenAtkBonus { get; init; } = 200;
    public int AluminumAcidDamageReduction { get; init; } = 200;
    public int ZincAcidReflectLp { get; init; } = 200;
    public int IronRustDefBonus { get; init; } = 200;
    public int CopperAcidDefBonus { get; init; } = 200;
    public int SulfurIronAtkBonus { get; init; } = 200;
    public int CompoundDefBonus { get; init; } = 200;
    public int HclMetalAtkBonus { get; init; } = 200;
    public int Cuso4IronDefPenalty { get; init; } = 200;

    public GameRulesConfig WithTimeConfig(int matchTimeLimitSeconds, int turnTimeLimitSeconds)
    {
        var clampedMatch = matchTimeLimitSeconds <= 0 ? 0 : Math.Clamp(matchTimeLimitSeconds, 300, 7200);
        var clampedTurn = Math.Clamp(turnTimeLimitSeconds <= 0 ? 60 : turnTimeLimitSeconds, 15, 300);
        return new GameRulesConfig
        {
            SchemaVersion = SchemaVersion,
            StartingLp = StartingLp,
            MaxLp = MaxLp,
            MinLp = MinLp,
            StartingHandSize = StartingHandSize,
            MaxHandSize = MaxHandSize,
            MaxMatchDurationSeconds = clampedMatch,
            TurnTimeLimitSeconds = clampedTurn,
            ChallengeTimeLimitSeconds = ChallengeTimeLimitSeconds,
            ChallengeCorrectRewardLp = ChallengeCorrectRewardLp,
            MaxChallengesPerTurn = MaxChallengesPerTurn,
            MaxChallengesPerMatch = MaxChallengesPerMatch,
            MaxElementFieldSlots = MaxElementFieldSlots,
            MaxSpellTrapSlots = MaxSpellTrapSlots,
            MaxAttacksPerTurn = MaxAttacksPerTurn,
            MaxNormalElementPlaysPerTurn = MaxNormalElementPlaysPerTurn,
            MaxSpellOrTrapPlaysPerTurn = MaxSpellOrTrapPlaysPerTurn,
            MaxPositionChangesPerCardPerTurn = MaxPositionChangesPerCardPerTurn,
            AllowFirstTurnDraw = AllowFirstTurnDraw,
            AllowFirstTurnAttack = AllowFirstTurnAttack,
            DiluteAcidDamageLp = DiluteAcidDamageLp,
            DiluteAcidMode = DiluteAcidMode,
            SynthesisMaterialSource = SynthesisMaterialSource,
            SodiumDirectAttackBonusLp = SodiumDirectAttackBonusLp,
            OxygenAtkBonus = OxygenAtkBonus,
            AluminumAcidDamageReduction = AluminumAcidDamageReduction,
            ZincAcidReflectLp = ZincAcidReflectLp,
            IronRustDefBonus = IronRustDefBonus,
            CopperAcidDefBonus = CopperAcidDefBonus,
            SulfurIronAtkBonus = SulfurIronAtkBonus,
            CompoundDefBonus = CompoundDefBonus,
            HclMetalAtkBonus = HclMetalAtkBonus,
            Cuso4IronDefPenalty = Cuso4IronDefPenalty
        };
    }

    public static GameRulesConfig DefaultV22() => new();
}
