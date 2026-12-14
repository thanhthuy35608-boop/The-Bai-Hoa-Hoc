using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class SavedModifierDto
{
    public string SourceKey { get; set; } = string.Empty;
    public string LabelVi { get; set; } = string.Empty;
    public int AtkDelta { get; set; }
    public int DefDelta { get; set; }
    public int RemainingTurns { get; set; }
    public bool AllowStacking { get; set; }
}

public sealed class SavedCardInstanceDto
{
    public Guid InstanceId { get; set; }
    public string CardCode { get; set; } = string.Empty;
    public CardZone Zone { get; set; }
    public int? FieldSlotIndex { get; set; }
    public BattlePosition Position { get; set; }
    public bool IsFaceDown { get; set; }
    public bool HasAttackedThisTurn { get; set; }
    public bool HasChangedPositionThisTurn { get; set; }
    public bool CannotAttackNextTurn { get; set; }
    public int HeatProtectionTurns { get; set; }
    public int AcidProtectionTurns { get; set; }
    public int CorrosionProtectionTurns { get; set; }
    public bool UsedOncePerTurnEffect { get; set; }
    public int DefenseHitsTaken { get; set; }
    public List<Guid> SynthesizedFromInstanceIds { get; set; } = new();
    public List<SavedModifierDto> Modifiers { get; set; } = new();
}

public sealed class SavedPlayerStateDto
{
    public Guid PlayerId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = "avatar-player";
    public string RankTier { get; set; } = "Đồng III";
    public int Rating { get; set; } = 1000;
    public bool IsAi { get; set; }
    public int LifePoints { get; set; }
    public bool ElementPlayedThisTurn { get; set; }
    public bool SpellOrTrapPlayedThisTurn { get; set; }
    public int ChallengesUsedThisTurn { get; set; }
    public int ChallengesUsedThisMatch { get; set; }
    public int AttacksUsedThisTurn { get; set; }
    public bool HeatingActiveThisTurn { get; set; }
    public bool NeutralizeProtectionThisTurn { get; set; }
    public bool OxygenBoostDisabledThisTurn { get; set; }
    public bool AluminumAcidReductionUsedThisTurn { get; set; }
    public bool ZincAcidReflectUsedThisTurn { get; set; }
    public bool CopperAcidDefUsedThisTurn { get; set; }
    public bool AtomicConservationUsedThisMatch { get; set; }
    public bool NaohNeutralizeUsedThisTurn { get; set; }
    public List<SavedCardInstanceDto> MainDeck { get; set; } = new();
    public List<SavedCardInstanceDto> ExtraDeck { get; set; } = new();
    public List<SavedCardInstanceDto> Hand { get; set; } = new();
    public List<SavedCardInstanceDto> MonsterSlots { get; set; } = new();
    public SavedCardInstanceDto? SpellTrapSlot { get; set; }
    public List<SavedCardInstanceDto> SpellTrapSlots { get; set; } = new();
    public List<SavedCardInstanceDto> Graveyard { get; set; } = new();
}

/// <summary>
/// Bản lưu trọn vẹn 100% trạng thái trận đấu hai phân hệ TV1 + TV2 (Save/Load JSON Round-Trip).
/// </summary>
public sealed class MatchSaveStateDto
{
    public string SchemaVersion { get; set; } = "2.2.0";
    public Guid SaveId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public string SaveName { get; set; } = string.Empty;
    public DateTime SavedAtUtc { get; set; }
    public Guid MatchId { get; set; }
    public Guid? RoomId { get; set; }
    public long Version { get; set; }
    public MatchMode Mode { get; set; }
    public MatchStatus Status { get; set; }
    public int TurnNumber { get; set; }
    public TurnPhase CurrentPhase { get; set; }
    public TurnPhase ReturnPhaseAfterDiscard { get; set; } = TurnPhase.Action;
    public Guid ActivePlayerId { get; set; }
    public Guid FirstPlayerId { get; set; }
    public DateTime MatchStartedAtUtc { get; set; }
    public DateTime TurnStartedAtUtc { get; set; }
    public double TotalPausedSeconds { get; set; }
    public int MatchTimeLimitSeconds { get; set; }
    public int TurnTimeLimitSeconds { get; set; } = 60;
    public Guid? WinnerPlayerId { get; set; }
    public MatchEndReason EndReason { get; set; }
    public SavedPlayerStateDto Player1 { get; set; } = new();
    public SavedPlayerStateDto Player2 { get; set; } = new();
    public List<string> UsedQuestionCodes { get; set; } = new();
    public List<ActionLogEntryDto> ActionLogs { get; set; } = new();
}
