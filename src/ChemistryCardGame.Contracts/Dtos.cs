namespace ChemistryCardGame.Contracts;

public sealed record SynthesisFormulaDto(
    string Formula,
    IReadOnlyDictionary<string, int> ElementCounts,
    IReadOnlyList<string> RequiredElements,
    bool IsComplex,
    bool RequiresBalanceCard,
    bool RequiresHeating,
    bool AllowDirectWithoutBalance = false);

public sealed record CardDefinitionDto(
    string CardCode,
    int SourceCardId,
    DeckSection DeckSection,
    CardCategory Category,
    string CategoryLabelVi,
    string Name,
    string Formula,
    int BaseAtk,
    int BaseDef,
    int StandardQuantity,
    bool IsInStandardDeck,
    CardGraphicTier GraphicTier,
    string EffectText,
    string KnowledgeText,
    string Topic,
    string SafetyNote,
    string? LinkedQuestionCode,
    SynthesisFormulaDto? Synthesis,
    string ArtworkPath,
    string ChemicalClass = "",
    int MaxCopies = 3);

public sealed record DeckEntryDto(
    string CardCode,
    int SourceCardId,
    string Name,
    CardCategory Category,
    int Quantity);

public sealed record DeckPresetDto(
    string DeckId,
    string Name,
    string Description,
    string Playstyle,
    int MainDeckSize,
    IReadOnlyDictionary<string, int> MainDeckBreakdown,
    IReadOnlyList<DeckEntryDto> MainDeckEntries);

public sealed record StandardDeckDto(
    string DeckId,
    string Name,
    bool IsLockedStandard,
    int MainDeckSize,
    int ExtraDeckSize,
    IReadOnlyDictionary<string, int> MainDeckBreakdown,
    IReadOnlyList<DeckEntryDto> MainDeckEntries,
    IReadOnlyList<DeckEntryDto> ExtraDeckEntries,
    IReadOnlyList<DeckPresetDto>? PresetDecks = null);

public sealed record CustomDeckEntryRequest(string CardCode, int Quantity);

public sealed record SaveCustomDeckRequest(
    string Name,
    IReadOnlyList<CustomDeckEntryRequest> Entries);

public sealed record DeckValidationResultDto(
    bool IsValid,
    int TotalCards,
    int ElementCount,
    int SpellCount,
    int TrapCount,
    int InvalidCategoryCount,
    IReadOnlyList<string> Errors);

public sealed record CustomDeckDto(
    string DeckId,
    string Name,
    bool IsPreset,
    bool IsSelected,
    string? Description,
    string? Playstyle,
    DeckValidationResultDto Validation,
    IReadOnlyList<DeckEntryDto> Entries,
    DateTime UpdatedAtUtc);

public sealed record CompoundCollectionItemDto(
    string CardCode,
    int SourceCardId,
    bool IsUnlocked,
    DateTime? UnlockedAtUtc,
    int SynthesisCount,
    CardDefinitionDto? Card);

public sealed record CompoundCollectionDto(
    int UnlockedCount,
    int TotalCompounds,
    IReadOnlyList<CompoundCollectionItemDto> Items);

public sealed record KnowledgeTopicDto(
    string Id,
    string Topic,
    string CoreKnowledgeVi,
    string GameApplicationVi);

public sealed record AudioSettingsDto(
    bool BgmEnabled,
    bool SfxEnabled,
    double BgmVolume,
    double SfxVolume,
    double MasterVolume = 1.0,
    bool MasterMuted = false);

public sealed record PlayerProfileDto(
    Guid PlayerId,
    string Username,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    int MatchesPlayed,
    int Wins,
    int Losses,
    int Draws,
    int ChallengesCorrect,
    int ChallengesTotal,
    AudioSettingsDto AudioSettings,
    PlayerRole Role = PlayerRole.Student,
    string? SchoolName = null,
    string? ClassName = null,
    int? BirthYear = null,
    string ActiveDeckId = "StandardDeckV2_2",
    int RankedMatchesPlayed = 0,
    int RankedWins = 0,
    int RankedLosses = 0,
    int RankedDraws = 0,
    int AiMatchesPlayed = 0,
    int AiWins = 0,
    int AiLosses = 0,
    int CurrentWinStreak = 0,
    int BestWinStreak = 0,
    int UnlockedCompoundCount = 0,
    int TotalCompoundCount = 188,
    string RankIcon = "🥉",
    string RankColorHex = "#cd7f32",
    string? NextRankName = null,
    int? NextRankMinRating = null);

public sealed record AuthResponseDto(
    string Token,
    DateTime ExpiresAtUtc,
    PlayerProfileDto Profile);

/// <summary>
/// Công khai trên Bảng xếp hạng: TUYỆT ĐỐI KHÔNG chứa trường học, lớp học hay năm sinh (bảo vệ quyền riêng tư học sinh).
/// </summary>
public sealed record LeaderboardEntryDto(
    int Position,
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    int MatchesPlayed,
    int Wins,
    int Losses,
    int Draws,
    double WinRate = 0,
    int CurrentWinStreak = 0,
    string RankIcon = "🥉",
    string RankColorHex = "#cd7f32",
    string? NextRankName = null,
    int? NextRankMinRating = null,
    int RankedMatchesPlayed = 0);

public sealed record MatchTimeConfigDto(
    int MatchTimeLimitSeconds = 0,
    int TurnTimeLimitSeconds = 60);

public sealed record RoomPlayerDto(
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    int Rating,
    string RankTier,
    bool IsHost,
    bool IsReady,
    bool IsConnected,
    string SelectedDeckId = "StandardDeckV2_2");

public sealed record RoomSnapshotDto(
    Guid RoomId,
    string RoomCode,
    RoomStatus Status,
    DateTime CreatedAtUtc,
    DateTime ExpiresAtUtc,
    Guid? MatchId,
    IReadOnlyList<RoomPlayerDto> Players,
    int MatchTimeLimitSeconds = 0,
    int TurnTimeLimitSeconds = 60);

public sealed record MatchmakingStatusDto(
    bool InQueue,
    int WaitSeconds,
    int CurrentSearchRange,
    Guid? MatchedRoomId,
    string? MatchedRoomCode,
    Guid? MatchedMatchId);

public sealed record ActiveMatchResumeDto(
    Guid MatchId,
    MatchMode Mode,
    string OpponentName,
    string OpponentRankTier,
    int TurnNumber,
    int ViewerLp,
    int OpponentLp,
    bool IsYourTurn,
    bool OpponentConnected,
    int ReconnectGraceSeconds,
    DateTime StartedAtUtc);

public sealed record CardInstanceViewDto(
    Guid InstanceId,
    string CardCode,
    int SourceCardId,
    string Name,
    string Formula,
    CardCategory Category,
    CardGraphicTier GraphicTier,
    int BaseAtk,
    int BaseDef,
    int EffectiveAtk,
    int EffectiveDef,
    BattlePosition Position,
    bool IsFaceDown,
    bool HasAttackedThisTurn,
    bool HasChangedPositionThisTurn,
    bool CannotAttackNextTurn,
    bool IsProtectedFromHeat,
    bool IsProtectedFromAcid,
    bool IsProtectedFromCorrosion,
    string ArtworkPath,
    IReadOnlyList<string> ActiveModifiers,
    string ChemicalClass = "",
    string CategoryLabelVi = "",
    int DefenseHitsTaken = 0);

public sealed record FieldSlotViewDto(
    int SlotIndex,
    CardInstanceViewDto? Card);

/// <summary>
/// Câu hỏi Thử Thách gửi cho client (đáp án A/B/C/D đã xáo; tuyệt đối KHÔNG chứa CorrectOption).
/// </summary>
public sealed record ChallengePromptDto(
    Guid ChallengeInstanceId,
    string QuestionCode,
    string CardTitle,
    string Prompt,
    IReadOnlyList<ChallengeOptionViewDto> ShuffledOptions,
    DateTime ExpiresAtUtc,
    int RemainingSeconds,
    int RewardLp);

public sealed record ChallengeOptionViewDto(
    string DisplayKey,
    string Text);

public sealed record ChallengeOutcomeDto(
    string QuestionCode,
    string SelectedDisplayKey,
    bool IsCorrect,
    bool TimedOut,
    int RewardedLp,
    string CorrectDisplayKey,
    string CorrectText,
    string Explanation);

public sealed record SynthesisCandidateDto(
    string RecipeCardCode,
    string Name,
    string Formula,
    int BaseAtk,
    int BaseDef,
    int RemainingCopies,
    bool IsComplex,
    bool RequiresBalanceCard,
    bool RequiresHeating,
    bool CanSynthesizeNow,
    string? UnavailableReason,
    IReadOnlyList<string> RequiredElements,
    string ArtworkPath,
    string ChemicalClass = "",
    string EffectText = "");

public sealed record SynthesisCheckRequestDto(
    IReadOnlyList<Guid> MaterialInstanceIds,
    Guid? BalanceCardInstanceId = null);

public sealed record SynthesisCheckResponseDto(
    bool CanSynthesize,
    IReadOnlyList<string> SelectedElementSymbols,
    bool HasBalanceSelected,
    IReadOnlyList<SynthesisCandidateDto> ValidMatches,
    IReadOnlyList<SynthesisCandidateDto> BlockedMatches,
    string? ErrorMessage);

public sealed record PlayerMatchViewDto(
    Guid PlayerId,
    string DisplayName,
    string AvatarKey,
    string RankTier,
    int Rating,
    bool IsAi,
    bool IsConnected,
    int LifePoints,
    int MaxLifePoints,
    int MainDeckCount,
    int ExtraDeckCount,
    int HandCount,
    int ChallengesUsedThisMatch,
    int ChallengesUsedThisTurn,
    int MaxChallengesPerMatch,
    int ChallengesRemaining,
    int AttacksUsedThisTurn,
    bool ElementPlayedThisTurn,
    bool SpellOrTrapPlayedThisTurn,
    bool HeatingActiveThisTurn,
    bool NeutralizeProtectionThisTurn,
    IReadOnlyList<CardInstanceViewDto> Hand,
    CardInstanceViewDto? DedicatedChallengeCard,
    IReadOnlyList<FieldSlotViewDto> MonsterSlots,
    IReadOnlyList<FieldSlotViewDto> SpellTrapSlots,
    IReadOnlyList<CardInstanceViewDto> Graveyard,
    IReadOnlyList<CardInstanceViewDto> ExtraDeck);

public sealed record CombatClashCardDto(
    Guid? InstanceId,
    string CardCode,
    string Name,
    string Formula,
    CardCategory Category,
    int EffectiveStat,
    string StatLabel,
    string ArtworkPath,
    bool IsPlayerAvatar);

public sealed record CombatClashDto(
    long EventId,
    int TurnNumber,
    Guid AttackerPlayerId,
    string AttackerPlayerName,
    Guid DefenderPlayerId,
    string DefenderPlayerName,
    bool IsDirectAttack,
    CombatClashCardDto AttackerCard,
    CombatClashCardDto DefenderCard,
    int DamageToDefenderLp,
    int DamageToAttackerLp,
    int DefenderRemainingLp,
    int AttackerRemainingLp,
    bool AttackerDestroyed,
    bool DefenderDestroyed,
    string HeadlineVi,
    string SummaryVi,
    DateTime OccurredAtUtc);

/// <summary>
/// Sự kiện hiệu ứng bài Phép / Bẫy / Tổng hợp để hiển thị ánh sáng ô bài và tia năng lượng trực tiếp trên sàn đấu.
/// </summary>
public sealed record EffectVisualDto(
    long EventId,
    string EffectKind,
    string CardCode,
    string CardName,
    string Formula,
    Guid ActorPlayerId,
    Guid? TargetPlayerId,
    int? SourceSlotIndex,
    int? TargetSlotIndex,
    string HeadlineVi,
    string DetailVi,
    string? StatDeltaText,
    DateTime OccurredAtUtc);

public sealed record ActionLogEntryDto(
    int SequenceNumber,
    int TurnNumber,
    Guid ActorPlayerId,
    string ActorName,
    string ActionType,
    string SummaryVi,
    DateTime TimestampUtc);

public sealed record MatchSnapshotDto(
    Guid MatchId,
    Guid? RoomId,
    long Version,
    MatchMode Mode,
    MatchStatus Status,
    int TurnNumber,
    TurnPhase CurrentPhase,
    Guid ActivePlayerId,
    Guid FirstPlayerId,
    int MatchRemainingSeconds,
    int TurnRemainingSeconds,
    bool CanPauseClock,
    Guid? WinnerPlayerId,
    MatchEndReason EndReason,
    string? EndReasonVi,
    PlayerMatchViewDto Viewer,
    PlayerMatchViewDto Opponent,
    ChallengePromptDto? ActiveChallenge,
    ChallengeOutcomeDto? LastChallengeOutcome,
    CombatClashDto? LastCombatClash,
    bool AiAttackPending,
    int AiAttackDelaySeconds,
    IReadOnlyList<SynthesisCandidateDto> AvailableSyntheses,
    IReadOnlyList<ActionLogEntryDto> RecentLogs,
    int MatchTimeLimitSeconds = 0,
    int TurnTimeLimitSeconds = 60,
    bool IsUnlimitedMatchTime = true,
    bool AllowSynthesisHints = false,
    int HandLimit = 6,
    int ExcessHandCount = 0,
    Guid? SuggestedDiscardCardInstanceId = null,
    EffectVisualDto? LastEffectVisual = null,
    IReadOnlyList<string>? NewlyUnlockedCardCodes = null,
    int? OpponentReconnectRemainingSeconds = null,
    bool PendingEndTurnAfterDiscard = false);

public sealed record CommandRequestDto
{
    public Guid ActionId { get; init; } = Guid.NewGuid();
    public GameCommandType CommandType { get; init; }
    public Guid? CardInstanceId { get; init; }
    public Guid? TargetCardInstanceId { get; init; }
    public string? RecipeCardCode { get; init; }
    public IReadOnlyList<Guid>? MaterialInstanceIds { get; init; }
    public Guid? BalanceCardInstanceId { get; init; }
    public BattlePosition PreferredPosition { get; init; } = BattlePosition.Attack;
    public int? FieldSlotIndex { get; init; }
    public string? SelectedOptionKey { get; init; }
}

public sealed record MatchHistoryEntryDto(
    Guid MatchId,
    MatchMode Mode,
    Guid Player1Id,
    string Player1Name,
    Guid Player2Id,
    string Player2Name,
    Guid? WinnerPlayerId,
    string? WinnerName,
    MatchEndReason EndReason,
    int FinalLpP1,
    int FinalLpP2,
    int TotalTurns,
    DateTime StartedAtUtc,
    DateTime EndedAtUtc);

public sealed record SavedMatchSummaryDto(
    Guid SaveId,
    string SaveName,
    string SchemaVersion,
    MatchMode Mode,
    int TurnNumber,
    int ViewerLp,
    int OpponentLp,
    DateTime SavedAtUtc);
