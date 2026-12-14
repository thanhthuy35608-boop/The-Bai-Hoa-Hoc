using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// Aggregate Root của một ván đấu Hóa Học Chiến Thuật (Composition sở hữu 2 PlayerMatchState + TurnManager).
/// </summary>
public sealed class MatchSession
{
    private readonly HashSet<Guid> _processedActionIds = new();
    private readonly List<ActionLogEntryDto> _actionLogs = new();
    private readonly HashSet<string> _usedQuestionCodes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(Guid PlayerId, string CardCode)> _pendingSynthesizedUnlocks = new();
    private readonly Dictionary<Guid, List<string>> _recentUnlockedByPlayer = new();
    private long _combatEventCounter = 0;
    private long _effectVisualCounter = 0;

    public Guid MatchId { get; }
    public Guid? RoomId { get; }
    public MatchMode Mode { get; }
    public MatchStatus Status { get; internal set; }
    public long Version { get; internal set; } = 1;
    public GameRulesConfig Rules { get; }

    public PlayerMatchState Player1 { get; }
    public PlayerMatchState Player2 { get; }
    public TurnManager Turn { get; }

    public ActiveChallengeState? ActiveChallenge { get; internal set; }
    public ChallengeOutcomeDto? LastChallengeOutcome { get; internal set; }
    public Guid? LastChallengeOutcomePlayerId { get; internal set; }
    public CombatClashDto? LastCombatClash { get; internal set; }
    public EffectVisualDto? LastEffectVisual { get; internal set; }
    public bool AiAttackPending { get; private set; }
    public DateTime? AiAttackScheduledAtUtc { get; private set; }
    public Guid? WinnerPlayerId { get; internal set; }
    public MatchEndReason EndReason { get; internal set; } = MatchEndReason.None;
    public DateTime? EndedAtUtc { get; internal set; }
    public IReadOnlyList<ActionLogEntryDto> ActionLogs => _actionLogs;
    public IReadOnlyCollection<string> UsedQuestionCodes => _usedQuestionCodes;

    public void SetAiAttackPending(DateTime? scheduledAtUtc)
    {
        AiAttackPending = scheduledAtUtc.HasValue;
        AiAttackScheduledAtUtc = scheduledAtUtc;
        Version++;
    }

    public void BumpVersion() => Version++;

    internal long NextCombatEventId() => ++_combatEventCounter;
    internal long NextEffectVisualEventId() => ++_effectVisualCounter;
    internal bool HasUsedQuestion(string questionCode) => _usedQuestionCodes.Contains(questionCode);
    internal void MarkQuestionUsed(string questionCode) => _usedQuestionCodes.Add(questionCode);
    internal void ResetUsedQuestions() => _usedQuestionCodes.Clear();

    internal void RecordSynthesizedCompound(Guid playerId, string cardCode)
    {
        _pendingSynthesizedUnlocks.Add((playerId, cardCode));
    }

    public List<(Guid PlayerId, string CardCode)> DrainPendingSynthesizedUnlocks()
    {
        var copy = _pendingSynthesizedUnlocks.ToList();
        _pendingSynthesizedUnlocks.Clear();
        return copy;
    }

    public void SetNewlyUnlockedForPlayer(Guid playerId, IEnumerable<string> newlyUnlockedCodes)
    {
        var list = newlyUnlockedCodes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (list.Count > 0)
            _recentUnlockedByPlayer[playerId] = list;
    }

    public MatchSession(
        Guid matchId,
        Guid? roomId,
        MatchMode mode,
        PlayerMatchState player1,
        PlayerMatchState player2,
        Guid firstPlayerId,
        DateTime startedAtUtc,
        GameRulesConfig rules)
    {
        MatchId = matchId == Guid.Empty ? Guid.NewGuid() : matchId;
        RoomId = roomId;
        Mode = mode;
        Player1 = player1 ?? throw new ArgumentNullException(nameof(player1));
        Player2 = player2 ?? throw new ArgumentNullException(nameof(player2));
        Rules = rules ?? GameRulesConfig.DefaultV22();
        Turn = new TurnManager(firstPlayerId, startedAtUtc);
        Status = MatchStatus.InProgress;
    }

    public bool IsParticipant(Guid playerId) => playerId == Player1.PlayerId || playerId == Player2.PlayerId;

    public PlayerMatchState GetPlayer(Guid playerId)
    {
        if (playerId == Player1.PlayerId) return Player1;
        if (playerId == Player2.PlayerId) return Player2;
        throw new UnauthorizedMatchActionException("Người chơi không tham gia trận đấu này.");
    }

    public PlayerMatchState GetOpponent(Guid playerId)
    {
        if (playerId == Player1.PlayerId) return Player2;
        if (playerId == Player2.PlayerId) return Player1;
        throw new UnauthorizedMatchActionException("Người chơi không tham gia trận đấu này.");
    }

    public bool HasProcessedAction(Guid actionId) => _processedActionIds.Contains(actionId);
    internal void MarkActionProcessed(Guid actionId) => _processedActionIds.Add(actionId);

    internal void AppendLog(Guid actorId, string actionType, string summaryVi, DateTime utcNow)
    {
        var actorName = actorId == Guid.Empty
            ? "Hệ thống"
            : (IsParticipant(actorId) ? GetPlayer(actorId).DisplayName : "Hệ thống");
        _actionLogs.Add(new ActionLogEntryDto(_actionLogs.Count + 1, Turn.TurnNumber, actorId, actorName, actionType, summaryVi, utcNow));
    }

    public bool CanPauseClock => Mode is MatchMode.PracticeAiEasy or MatchMode.PracticeAiHard;

    public void SetPaused(bool paused, DateTime utcNow)
    {
        if (!CanPauseClock || Status == MatchStatus.Finished)
            return;

        if (paused)
        {
            Status = MatchStatus.Paused;
            Turn.PauseClock(utcNow);
        }
        else if (Status == MatchStatus.Paused)
        {
            Status = MatchStatus.InProgress;
            Turn.ResumeClock(utcNow);
        }
    }

    public MatchSnapshotDto ToSnapshotFor(
        Guid viewerPlayerId,
        DateTime utcNow,
        SynthesisResolver synthesisResolver,
        int reconnectGraceSeconds = 120)
    {
        var viewer = GetPlayer(viewerPlayerId);
        var opponent = GetOpponent(viewerPlayerId);
        var activeChallengeDto = ActiveChallenge is not null && !ActiveChallenge.IsResolved && ActiveChallenge.PlayerId == viewerPlayerId
            ? ActiveChallenge.ToClientPrompt(utcNow)
            : null;

        // Mục 5.2: Phân biệt chế độ gợi ý tổng hợp
        // - AI Cơ bản (PracticeAiEasy): bật gợi ý tự động cho người mới
        // - AI Thử thách (PracticeAiHard) & Đấu Online (QuickMatch / PrivateRoom): KHÔNG tự động gửi gợi ý cho người chơi
        // - Riêng chính AI (viewer.IsAi == true) được đọc danh sách ứng viên từ các lá công khai của chính mình
        var allowHints = Mode == MatchMode.PracticeAiEasy;
        var shouldComputeCandidates = Turn.ActivePlayerId == viewerPlayerId
            && Status == MatchStatus.InProgress
            && (allowHints || viewer.IsAi);

        var syntheses = shouldComputeCandidates
            ? synthesisResolver.ComputeAvailableSyntheses(viewer, Rules)
            : Array.Empty<SynthesisCandidateDto>();

        var aiDelaySec = AiAttackPending && AiAttackScheduledAtUtc.HasValue
            ? Math.Max(0, (int)Math.Ceiling((AiAttackScheduledAtUtc.Value - utcNow).TotalSeconds))
            : 0;

        var viewerChallengeOutcome = LastChallengeOutcome is not null && LastChallengeOutcomePlayerId == viewerPlayerId
            ? LastChallengeOutcome
            : null;

        var excessHand = Turn.ActivePlayerId == viewerPlayerId && Turn.CurrentState.Phase == TurnPhase.DiscardPending
            ? Math.Max(0, viewer.Hand.Count - Rules.MaxHandSize)
            : 0;
        var suggestedDiscardId = excessHand > 0 ? viewer.GetOldestHandCard()?.InstanceId : null;

        int? oppReconnectRem = null;
        if (!opponent.IsAi && !opponent.IsConnected && opponent.DisconnectedAtUtc.HasValue && Status == MatchStatus.InProgress)
        {
            var elapsed = (int)Math.Floor((utcNow - opponent.DisconnectedAtUtc.Value).TotalSeconds);
            oppReconnectRem = Math.Max(0, reconnectGraceSeconds - elapsed);
        }

        _recentUnlockedByPlayer.TryGetValue(viewerPlayerId, out var newlyUnlocked);

        return new MatchSnapshotDto(
            MatchId,
            RoomId,
            Version,
            Mode,
            Status,
            Turn.TurnNumber,
            Turn.CurrentState.Phase,
            Turn.ActivePlayerId,
            Turn.FirstPlayerId,
            Turn.GetMatchRemainingSeconds(utcNow, Rules),
            Turn.GetTurnRemainingSeconds(utcNow, Rules),
            CanPauseClock,
            WinnerPlayerId,
            EndReason,
            FormatEndReasonVi(EndReason, Rules, viewerPlayerId, WinnerPlayerId),
            viewer.ToViewDto(isViewer: true, opponent, Rules),
            opponent.ToViewDto(isViewer: false, viewer, Rules),
            activeChallengeDto,
            viewerChallengeOutcome,
            LastCombatClash,
            AiAttackPending,
            aiDelaySec,
            syntheses,
            _actionLogs.TakeLast(40).ToList(),
            MatchTimeLimitSeconds: Rules.MaxMatchDurationSeconds,
            TurnTimeLimitSeconds: Rules.TurnTimeLimitSeconds,
            IsUnlimitedMatchTime: Rules.MaxMatchDurationSeconds <= 0,
            AllowSynthesisHints: allowHints,
            HandLimit: Rules.MaxHandSize,
            ExcessHandCount: excessHand,
            SuggestedDiscardCardInstanceId: suggestedDiscardId,
            LastEffectVisual: LastEffectVisual,
            NewlyUnlockedCardCodes: newlyUnlocked?.ToList() ?? new List<string>(),
            OpponentReconnectRemainingSeconds: oppReconnectRem,
            PendingEndTurnAfterDiscard: excessHand > 0 && Turn.ReturnPhaseAfterDiscard == TurnPhase.End);
    }

    public MatchSaveStateDto ExportSaveState(Guid saveId, Guid ownerPlayerId, string saveName, DateTime utcNow)
    {
        return new MatchSaveStateDto
        {
            SchemaVersion = "2.2.0",
            SaveId = saveId == Guid.Empty ? Guid.NewGuid() : saveId,
            OwnerPlayerId = ownerPlayerId,
            SaveName = string.IsNullOrWhiteSpace(saveName) ? $"Trận lượt {Turn.TurnNumber}" : saveName.Trim(),
            SavedAtUtc = utcNow,
            MatchId = MatchId,
            RoomId = RoomId,
            Version = Version,
            Mode = Mode,
            Status = Status,
            TurnNumber = Turn.TurnNumber,
            CurrentPhase = Turn.CurrentState.Phase == TurnPhase.ChallengePending ? TurnPhase.Action : Turn.CurrentState.Phase,
            ReturnPhaseAfterDiscard = Turn.ReturnPhaseAfterDiscard,
            ActivePlayerId = Turn.ActivePlayerId,
            FirstPlayerId = Turn.FirstPlayerId,
            MatchStartedAtUtc = Turn.MatchStartedAtUtc,
            TurnStartedAtUtc = Turn.TurnStartedAtUtc,
            TotalPausedSeconds = Turn.TotalPausedDuration.TotalSeconds,
            MatchTimeLimitSeconds = Rules.MaxMatchDurationSeconds,
            TurnTimeLimitSeconds = Rules.TurnTimeLimitSeconds,
            WinnerPlayerId = WinnerPlayerId,
            EndReason = EndReason,
            Player1 = ExportPlayer(Player1),
            Player2 = ExportPlayer(Player2),
            UsedQuestionCodes = _usedQuestionCodes.ToList(),
            ActionLogs = _actionLogs.ToList()
        };
    }

    public static MatchSession RestoreFromSaveState(MatchSaveStateDto save, IDeckProvider deckProvider, GameRulesConfig baseRules)
    {
        if (save is null)
            throw new SaveCorruptedException("Dữ liệu tệp lưu rỗng.");
        if (!string.Equals(save.SchemaVersion, "2.2.0", StringComparison.Ordinal))
            throw new SaveCorruptedException($"Phiên bản schema tệp lưu không tương thích: '{save.SchemaVersion}'.");
        if (save.Player1 is null || save.Player2 is null || save.Player1.PlayerId == Guid.Empty || save.Player2.PlayerId == Guid.Empty)
            throw new SaveCorruptedException("Tệp lưu thiếu thông tin người chơi hợp lệ.");
        if (save.TurnNumber < 1)
            throw new SaveCorruptedException("Số lượt trong tệp lưu không hợp lệ.");

        var rules = save.TurnTimeLimitSeconds > 0
            ? baseRules.WithTimeConfig(save.MatchTimeLimitSeconds, save.TurnTimeLimitSeconds)
            : baseRules;

        var p1 = RestorePlayer(save.Player1, deckProvider, rules);
        var p2 = RestorePlayer(save.Player2, deckProvider, rules);

        var session = new MatchSession(
            save.MatchId == Guid.Empty ? Guid.NewGuid() : save.MatchId,
            save.RoomId,
            save.Mode,
            p1,
            p2,
            save.FirstPlayerId == Guid.Empty ? p1.PlayerId : save.FirstPlayerId,
            save.MatchStartedAtUtc == default ? DateTime.UtcNow : save.MatchStartedAtUtc,
            rules);

        session.Version = Math.Max(1, save.Version);
        session.Status = save.Status == MatchStatus.Paused ? MatchStatus.InProgress : save.Status;
        session.WinnerPlayerId = save.WinnerPlayerId;
        session.EndReason = save.EndReason;
        session.Turn.Restore(
            save.TurnNumber,
            save.ActivePlayerId == Guid.Empty ? p1.PlayerId : save.ActivePlayerId,
            save.CurrentPhase,
            save.TurnStartedAtUtc == default ? DateTime.UtcNow : save.TurnStartedAtUtc,
            TimeSpan.FromSeconds(Math.Max(0, save.TotalPausedSeconds)),
            save.ReturnPhaseAfterDiscard);

        if (save.UsedQuestionCodes is not null)
        {
            foreach (var code in save.UsedQuestionCodes)
                session._usedQuestionCodes.Add(code);
        }

        if (save.ActionLogs is not null)
            session._actionLogs.AddRange(save.ActionLogs);

        return session;
    }

    private static SavedPlayerStateDto ExportPlayer(PlayerMatchState p) => new()
    {
        PlayerId = p.PlayerId,
        DisplayName = p.DisplayName,
        AvatarKey = p.AvatarKey,
        RankTier = p.RankTier,
        Rating = p.Rating,
        IsAi = p.IsAi,
        LifePoints = p.LifePoints.CurrentLp,
        ElementPlayedThisTurn = p.ElementPlayedThisTurn,
        SpellOrTrapPlayedThisTurn = p.SpellOrTrapPlayedThisTurn,
        ChallengesUsedThisTurn = p.ChallengesUsedThisTurn,
        ChallengesUsedThisMatch = p.ChallengesUsedThisMatch,
        AttacksUsedThisTurn = p.AttacksUsedThisTurn,
        HeatingActiveThisTurn = p.HeatingActiveThisTurn,
        NeutralizeProtectionThisTurn = p.NeutralizeProtectionThisTurn,
        OxygenBoostDisabledThisTurn = p.OxygenBoostDisabledThisTurn,
        AluminumAcidReductionUsedThisTurn = p.AluminumAcidReductionUsedThisTurn,
        ZincAcidReflectUsedThisTurn = p.ZincAcidReflectUsedThisTurn,
        CopperAcidDefUsedThisTurn = p.CopperAcidDefUsedThisTurn,
        AtomicConservationUsedThisMatch = p.AtomicConservationUsedThisMatch,
        NaohNeutralizeUsedThisTurn = p.NaohNeutralizeUsedThisTurn,
        MainDeck = p.MainDeck.Select(c => ExportCard(c, null)).ToList(),
        ExtraDeck = p.ExtraDeck.Select(c => ExportCard(c, null)).ToList(),
        Hand = p.Hand.Select(c => ExportCard(c, null)).ToList(),
        MonsterSlots = p.Board.MonsterSlots.Where(s => s.Occupant is not null).Select(s => ExportCard(s.Occupant!, s.SlotIndex)).ToList(),
        SpellTrapSlot = p.Board.SpellTrapSlot is null ? null : ExportCard(p.Board.SpellTrapSlot, null),
        SpellTrapSlots = p.Board.SpellTrapSlots.Where(s => s.Occupant is not null).Select(s => ExportCard(s.Occupant!, s.SlotIndex)).ToList(),
        Graveyard = p.Graveyard.Select(c => ExportCard(c, null)).ToList()
    };

    private static SavedCardInstanceDto ExportCard(CardInstance c, int? slotIndex) => new()
    {
        InstanceId = c.InstanceId,
        CardCode = c.Definition.CardCode,
        Zone = c.Zone,
        FieldSlotIndex = slotIndex,
        Position = c.Position,
        IsFaceDown = c.IsFaceDown,
        HasAttackedThisTurn = c.HasAttackedThisTurn,
        HasChangedPositionThisTurn = c.HasChangedPositionThisTurn,
        CannotAttackNextTurn = c.CannotAttackNextTurn,
        HeatProtectionTurns = c.HeatProtectionTurns,
        AcidProtectionTurns = c.AcidProtectionTurns,
        CorrosionProtectionTurns = c.CorrosionProtectionTurns,
        UsedOncePerTurnEffect = c.UsedOncePerTurnEffect,
        DefenseHitsTaken = c.DefenseHitsTaken,
        SynthesizedFromInstanceIds = c.SynthesizedFromInstanceIds.ToList(),
        Modifiers = c.Modifiers.Select(m => new SavedModifierDto
        {
            SourceKey = m.SourceKey,
            LabelVi = m.LabelVi,
            AtkDelta = m.AtkDelta,
            DefDelta = m.DefDelta,
            RemainingTurns = m.RemainingTurns,
            AllowStacking = m.AllowStacking
        }).ToList()
    };

    private static PlayerMatchState RestorePlayer(SavedPlayerStateDto dto, IDeckProvider deckProvider, GameRulesConfig rules)
    {
        var mainDeck = dto.MainDeck.Select(c => RestoreCard(c, dto.PlayerId, CardZone.MainDeck, deckProvider)).ToList();
        var extraDeck = dto.ExtraDeck.Select(c => RestoreCard(c, dto.PlayerId, CardZone.ExtraDeck, deckProvider)).ToList();
        var state = new PlayerMatchState(
            dto.PlayerId, dto.DisplayName, dto.AvatarKey, dto.RankTier, dto.Rating, dto.IsAi, rules, mainDeck, extraDeck);

        var chDef = deckProvider.GetAllCards().FirstOrDefault(c => c.Category == CardCategory.Challenge);
        if (chDef is not null)
            state.AttachDedicatedChallengeCard(new CardInstance(Guid.NewGuid(), dto.PlayerId, chDef, CardZone.Hand));

        state.LifePoints.Restore(dto.LifePoints);
        state.ElementPlayedThisTurn = dto.ElementPlayedThisTurn;
        state.SpellOrTrapPlayedThisTurn = dto.SpellOrTrapPlayedThisTurn;
        state.ChallengesUsedThisTurn = dto.ChallengesUsedThisTurn;
        state.ChallengesUsedThisMatch = dto.ChallengesUsedThisMatch;
        state.AttacksUsedThisTurn = dto.AttacksUsedThisTurn;
        state.HeatingActiveThisTurn = dto.HeatingActiveThisTurn;
        state.NeutralizeProtectionThisTurn = dto.NeutralizeProtectionThisTurn;
        state.OxygenBoostDisabledThisTurn = dto.OxygenBoostDisabledThisTurn;
        state.AluminumAcidReductionUsedThisTurn = dto.AluminumAcidReductionUsedThisTurn;
        state.ZincAcidReflectUsedThisTurn = dto.ZincAcidReflectUsedThisTurn;
        state.CopperAcidDefUsedThisTurn = dto.CopperAcidDefUsedThisTurn;
        state.AtomicConservationUsedThisMatch = dto.AtomicConservationUsedThisMatch;
        state.NaohNeutralizeUsedThisTurn = dto.NaohNeutralizeUsedThisTurn;

        foreach (var h in dto.Hand)
            state.AddCardToHand(RestoreCard(h, dto.PlayerId, CardZone.Hand, deckProvider));
        foreach (var g in dto.Graveyard)
            state.Graveyard.Add(RestoreCard(g, dto.PlayerId, CardZone.Graveyard, deckProvider));
        foreach (var m in dto.MonsterSlots)
        {
            var card = RestoreCard(m, dto.PlayerId, CardZone.FieldMonster, deckProvider);
            state.Board.RestoreSlot(m.FieldSlotIndex ?? 0, card);
        }
        if (dto.SpellTrapSlots is { Count: > 0 })
        {
            foreach (var stDto in dto.SpellTrapSlots)
            {
                var st = RestoreCard(stDto, dto.PlayerId, CardZone.FieldSpellTrap, deckProvider);
                state.Board.RestoreSpellTrapSlot(Math.Min(stDto.FieldSlotIndex ?? 0, state.Board.MaxSpellTrapSlots - 1), st);
            }
        }
        else if (dto.SpellTrapSlot is not null)
        {
            var st = RestoreCard(dto.SpellTrapSlot, dto.PlayerId, CardZone.FieldSpellTrap, deckProvider);
            state.Board.RestoreSpellTrap(st);
        }

        return state;
    }

    private static CardInstance RestoreCard(SavedCardInstanceDto dto, Guid ownerId, CardZone zone, IDeckProvider deckProvider)
    {
        CardDefinition def;
        try
        {
            def = deckProvider.GetCardByCode(dto.CardCode);
        }
        catch (Exception ex)
        {
            throw new SaveCorruptedException($"Mã thẻ không tồn tại trong tệp lưu: '{dto.CardCode}'.", ex);
        }

        var inst = new CardInstance(dto.InstanceId, ownerId, def, zone)
        {
            Position = dto.Position,
            IsFaceDown = dto.IsFaceDown,
            HasAttackedThisTurn = dto.HasAttackedThisTurn,
            HasChangedPositionThisTurn = dto.HasChangedPositionThisTurn,
            CannotAttackNextTurn = dto.CannotAttackNextTurn,
            HeatProtectionTurns = dto.HeatProtectionTurns,
            AcidProtectionTurns = dto.AcidProtectionTurns,
            CorrosionProtectionTurns = dto.CorrosionProtectionTurns,
            UsedOncePerTurnEffect = dto.UsedOncePerTurnEffect,
            DefenseHitsTaken = dto.DefenseHitsTaken
        };
        if (dto.SynthesizedFromInstanceIds.Count > 0)
            inst.RecordSynthesisMaterials(dto.SynthesizedFromInstanceIds);
        foreach (var m in dto.Modifiers)
            inst.AddModifier(new StatModifier(m.SourceKey, m.LabelVi, m.AtkDelta, m.DefDelta, m.RemainingTurns, m.AllowStacking));
        return inst;
    }

    private static string? FormatEndReasonVi(MatchEndReason reason, GameRulesConfig rules, Guid viewerPlayerId, Guid? winnerPlayerId) => reason switch
    {
        MatchEndReason.LifePointsZero => "Điểm sinh mệnh (LP) về 0",
        MatchEndReason.DeckOut => "Hết bài Main Deck (so LP)",
        MatchEndReason.MatchTimeLimit => $"Hết {Math.Max(1, rules.MaxMatchDurationSeconds / 60)} phút trận đấu (so LP → Tổng ATK sân → Hòa)",
        MatchEndReason.Surrender => winnerPlayerId == viewerPlayerId
            ? "Đối thủ đã đầu hàng"
            : "Bạn đã đầu hàng đối thủ",
        MatchEndReason.DisconnectForfeit => winnerPlayerId == viewerPlayerId
            ? "Đối thủ mất kết nối quá thời gian cho phép"
            : "Bạn mất kết nối quá thời gian cho phép",
        _ => null
    };
}
