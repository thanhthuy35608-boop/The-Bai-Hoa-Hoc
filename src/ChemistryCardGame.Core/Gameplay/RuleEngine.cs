using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// Bộ máy Luật chơi Trung tâm (TV1 — Pure C# Core, Authoritative).
/// Điều phối Command → State Guard → Resolvers → Always-5 Refill + End-of-Turn +1 Card + Max-6 Hand Cap (DiscardPending khi > 6 lá) → Win Condition → Domain Events (Observer).
/// </summary>
public sealed class RuleEngine
{
    private readonly IDeckProvider _deckProvider;
    private readonly DeckValidator _deckValidator;
    private readonly DeckShuffler _deckShuffler;
    private readonly SynthesisResolver _synthesisResolver;
    private readonly CombatResolver _combatResolver;
    private readonly EffectResolver _effectResolver;
    private readonly QuestionResolver _questionResolver;
    private readonly IRandomProvider _random;
    private readonly IGameEventPublisher _events;

    public SynthesisResolver SynthesisResolver => _synthesisResolver;

    public RuleEngine(
        IDeckProvider deckProvider,
        DeckValidator deckValidator,
        DeckShuffler deckShuffler,
        SynthesisResolver synthesisResolver,
        CombatResolver combatResolver,
        EffectResolver effectResolver,
        QuestionResolver questionResolver,
        IRandomProvider random,
        IGameEventPublisher events)
    {
        _deckProvider = deckProvider;
        _deckValidator = deckValidator;
        _deckShuffler = deckShuffler;
        _synthesisResolver = synthesisResolver;
        _combatResolver = combatResolver;
        _effectResolver = effectResolver;
        _questionResolver = questionResolver;
        _random = random;
        _events = events;
    }

    public MatchSession StartStandardMatch(
        Guid matchId,
        Guid? roomId,
        MatchMode mode,
        (Guid Id, string Name, string Avatar, string Rank, int Rating, bool IsAi) p1Info,
        (Guid Id, string Name, string Avatar, string Rank, int Rating, bool IsAi) p2Info,
        GameRulesConfig rules,
        DateTime utcNow,
        Guid? forcedFirstPlayerId = null,
        DeckDefinition? p1CustomDeck = null,
        DeckDefinition? p2CustomDeck = null)
    {
        var defaultDeck = _deckProvider.GetStandardDeckV22();
        var deck1 = p1CustomDeck ?? defaultDeck;
        var deck2 = p2CustomDeck ?? defaultDeck;
        _deckValidator.ValidateStandardDeck(deck1);
        _deckValidator.ValidateStandardDeck(deck2);

        // Xáo Main Deck 40 lá độc lập cho từng người chơi bằng Fisher-Yates
        var p1Main = _deckShuffler.Shuffle(deck1.MaterializeMainDeck(p1Info.Id), _random);
        var p2Main = _deckShuffler.Shuffle(deck2.MaterializeMainDeck(p2Info.Id), _random);
        var p1Extra = deck1.MaterializeExtraDeck(p1Info.Id);
        var p2Extra = deck2.MaterializeExtraDeck(p2Info.Id);

        var p1 = new PlayerMatchState(p1Info.Id, p1Info.Name, p1Info.Avatar, p1Info.Rank, p1Info.Rating, p1Info.IsAi, rules, p1Main, p1Extra);
        var p2 = new PlayerMatchState(p2Info.Id, p2Info.Name, p2Info.Avatar, p2Info.Rank, p2Info.Rating, p2Info.IsAi, rules, p2Main, p2Extra);

        var challengeDef = _deckProvider.GetAllCards().FirstOrDefault(c => c.Category == CardCategory.Challenge);
        if (challengeDef is not null)
        {
            p1.AttachDedicatedChallengeCard(new CardInstance(Guid.NewGuid(), p1Info.Id, challengeDef, CardZone.Hand));
            p2.AttachDedicatedChallengeCard(new CardInstance(Guid.NewGuid(), p2Info.Id, challengeDef, CardZone.Hand));
        }

        // Mỗi người rút 5 lá đầu trận (rút bù tức thì về 5 lá khi thiếu; mức trần tối đa 6 lá trên tay)
        for (var i = 0; i < rules.StartingHandSize; i++)
        {
            p1.DrawTopNonChallengeCard();
            p2.DrawTopNonChallengeCard();
        }

        var firstPlayerId = forcedFirstPlayerId ?? (_random.NextInt(0, 2) == 0 ? p1.PlayerId : p2.PlayerId);
        var session = new MatchSession(matchId, roomId, mode, p1, p2, firstPlayerId, utcNow, rules);
        var firstName = session.GetPlayer(firstPlayerId).DisplayName;
        var timeDesc = rules.MaxMatchDurationSeconds > 0
            ? $"{rules.MaxMatchDurationSeconds / 60} phút / {rules.TurnTimeLimitSeconds}s mỗi lượt"
            : $"Không giới hạn tổng giờ / {rules.TurnTimeLimitSeconds}s mỗi lượt";
        var summary = $"Bắt đầu trận {mode} (Bộ bài 40 lá: 32 Nguyên tố + 5 Phép + 3 Bẫy · {timeDesc}). {firstName} đi trước.";
        session.AppendLog(Guid.Empty, "MatchStart", summary, utcNow);

        _events.Publish(new MatchStartedEvent(
            Guid.NewGuid(), session.MatchId, p1.PlayerId, p2.PlayerId, firstPlayerId, mode, utcNow, summary));

        return session;
    }

    public bool ExecuteCommand(MatchSession session, IGameCommand command, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(command);

        if (session.HasProcessedAction(command.ActionId))
            return false; // Idempotency: chống nhân đôi thẻ hoặc xử lý trùng khi bấm liên tục / retry mạng

        if (!session.IsParticipant(command.ActorPlayerId))
            throw new UnauthorizedMatchActionException("Tài khoản không thuộc trận đấu này.");

        if (session.Status == MatchStatus.Finished)
            throw new MatchRuleViolationException("Trận đấu đã kết thúc.");
        if (session.Status == MatchStatus.Paused && command.CommandType != GameCommandType.Surrender)
            throw new MatchRuleViolationException("Trận đấu đang tạm dừng — hãy tiếp tục trước khi thao tác.");

        if (ProcessTimeouts(session, utcNow) && session.Status == MatchStatus.Finished)
            return true;

        if (command.CommandType != GameCommandType.Surrender && session.Turn.ActivePlayerId != command.ActorPlayerId)
            throw new UnauthorizedMatchActionException("Chưa tới lượt của bạn.");

        // Guard mức trần tối đa 6 lá trên tay: nếu kỹ năng, hiệu ứng Công – Thủ hoặc phần thưởng làm tay > MaxHandSize (và không phải ChallengePending) -> kích hoạt pha Bỏ bài thừa!
        var activePlayer = session.GetPlayer(session.Turn.ActivePlayerId);
        if (command.CommandType != GameCommandType.Surrender
            && session.Turn.CurrentState.Phase != TurnPhase.ChallengePending
            && activePlayer.Hand.Count > session.Rules.MaxHandSize)
        {
            EnforceHandLimitAfterStateChange(session, activePlayer, utcNow);
        }

        // State Pattern Guard kiểm tra pha hợp lệ
        session.Turn.CurrentState.EnsureAllowed(command.CommandType);

        command.Execute(session, this, utcNow);
        session.MarkActionProcessed(command.ActionId);
        session.Version++;

        CheckLifePointVictory(session, utcNow);
        if (session.Status == MatchStatus.InProgress)
        {
            EnforceHandLimitAfterStateChange(session, session.GetPlayer(session.Turn.ActivePlayerId), utcNow);
        }
        return true;
    }

    private static int GetRefillTargetHandSize(MatchSession session) =>
        Math.Max(1, Math.Min(session.Rules.StartingHandSize, session.Rules.MaxHandSize));

    /// <summary>
    /// Quy tắc rút bù tức thì về mức tay bài chuẩn (5 lá): ngay khi số lá trên tay &lt; 5 (sau đặt Nguyên tố,
    /// kích hoạt Phép, úp Bẫy, Tổng hợp Hợp chất hoặc kết thúc lượt), hệ thống lập tức rút bù từ Main Deck
    /// cho đến khi đủ 5 lá (không rút thêm khi đã có 5 hoặc 6 lá). Nếu Main Deck đã hết: kết thúc bằng DeckOut khi triggerDeckOutOnEmpty = true.
    /// </summary>
    private int RefillHandToTarget(MatchSession session, PlayerMatchState player, DateTime utcNow, bool triggerDeckOutOnEmpty = false)
    {
        if (session.Status != MatchStatus.InProgress)
            return 0;

        var targetHandSize = GetRefillTargetHandSize(session);
        var drawnCount = 0;
        while (player.Hand.Count < targetHandSize)
        {
            var drawn = player.DrawTopCard();
            if (drawn is null)
            {
                if (triggerDeckOutOnEmpty)
                    ResolveDeckOutWinner(session, player, utcNow);
                break;
            }
            drawnCount++;
        }

        return drawnCount;
    }

    /// <summary>
    /// Luật mức trần tay bài (Max = 6): nếu kỹ năng, hiệu ứng Công – Thủ hoặc phần thưởng khiến số bài > MaxHandSize,
    /// kích hoạt pha Bỏ bài thừa (DiscardPending), bắt buộc chọn bỏ cho đến khi còn đúng MaxHandSize lá.
    /// </summary>
    private void EnforceHandLimitAfterStateChange(MatchSession session, PlayerMatchState actor, DateTime? utcNow = null)
    {
        if (session.Status != MatchStatus.InProgress)
            return;
        if (session.ActiveChallenge is { IsResolved: false })
            return;
        if (actor.PlayerId == session.Turn.ActivePlayerId && actor.Hand.Count > session.Rules.MaxHandSize)
        {
            var wasAlreadyDiscardPending = session.Turn.CurrentState.Phase == TurnPhase.DiscardPending;
            session.Turn.EnterDiscardPending();
            if (!wasAlreadyDiscardPending && utcNow.HasValue)
            {
                var excess = actor.Hand.Count - session.Rules.MaxHandSize;
                var summary = $"{actor.DisplayName} đang có {actor.Hand.Count}/{session.Rules.MaxHandSize} lá trên tay — kích hoạt pha Bỏ bài thừa (bắt buộc chọn bỏ {excess} lá cho đến khi còn {session.Rules.MaxHandSize} lá).";
                session.AppendLog(actor.PlayerId, "DiscardPhaseTriggered", summary, utcNow.Value);
            }
        }
    }

    internal void ExecuteDiscardCard(MatchSession session, DiscardCardCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        if (actor.Hand.Count <= session.Rules.MaxHandSize)
        {
            if (session.Turn.ReturnPhaseAfterDiscard == TurnPhase.End)
                CompleteTurnAdvanceAfterDraw(session, utcNow, timedOut: false, refilledCount: 0, endTurnBonusDrawn: false, afterEndTurnDiscard: true);
            else
                session.Turn.ExitDiscardPending();
            throw new MatchRuleViolationException($"Bài trên tay hiện không vượt quá mức trần {session.Rules.MaxHandSize} lá.");
        }

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài đã chọn trên tay của bạn.");

        actor.SendToGraveyard(card);
        var remainingExcess = Math.Max(0, actor.Hand.Count - session.Rules.MaxHandSize);
        var summary = remainingExcess > 0
            ? $"{actor.DisplayName} bỏ lá {card.Definition.Name} ({card.Definition.Formula}) vào Mộ (còn {actor.Hand.Count}/{session.Rules.MaxHandSize} lá — cần bỏ thêm {remainingExcess} lá)."
            : $"{actor.DisplayName} bỏ lá {card.Definition.Name} ({card.Definition.Formula}) vào Mộ (đã về đúng mức trần {session.Rules.MaxHandSize} lá trên tay).";
        session.AppendLog(actor.PlayerId, "DiscardCard", summary, utcNow);

        if (actor.Hand.Count <= session.Rules.MaxHandSize)
        {
            if (session.Turn.ReturnPhaseAfterDiscard == TurnPhase.End)
            {
                CompleteTurnAdvanceAfterDraw(session, utcNow, timedOut: false, refilledCount: 0, endTurnBonusDrawn: false, afterEndTurnDiscard: true);
            }
            else
            {
                session.Turn.ExitDiscardPending();
            }
        }
    }

    internal void ExecutePlayElement(MatchSession session, PlayElementCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        if (actor.ElementPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được đặt tối đa 1 lá Nguyên tố/đơn chất từ tay.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trong tay của bạn.");
        if (!card.Definition.CanNormalPlayFromHand())
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không thể đặt vào ô Nguyên tố theo cách thông thường.");

        var lpBefore = actor.LifePoints.CurrentLp;
        var slotIndex = actor.Board.PlaceMonster(card, cmd.Position, cmd.FieldSlotIndex);
        actor.Hand.Remove(card);
        actor.ElementPlayedThisTurn = true;

        var triggerNotes = _effectResolver.ApplyOnElementPlayTriggers(actor, card);
        var targetHandSize = GetRefillTargetHandSize(session);
        var refilled = RefillHandToTarget(session, actor, utcNow, triggerDeckOutOnEmpty: false);
        var isFaceDownDefense = cmd.Position == BattlePosition.Defense;
        var summary = isFaceDownDefense
            ? $"{actor.DisplayName} đặt úp 1 lá phòng thủ (thế Thủ) vào ô {slotIndex + 1}."
            : $"{actor.DisplayName} đặt {card.Definition.Name} ({card.Definition.Formula}) vào ô {slotIndex + 1} ở thế Công.";
        if (triggerNotes.Count > 0)
            summary += " " + string.Join(" ", triggerNotes);
        if (refilled > 0)
            summary += $" Rút bù ngay +{refilled} thẻ để luôn đủ {targetHandSize} lá trên tay.";

        session.AppendLog(actor.PlayerId, "PlayElement", summary, utcNow);
        _events.Publish(new CardPlayedEvent(
            Guid.NewGuid(),
            session.MatchId,
            actor.PlayerId,
            card.InstanceId,
            isFaceDownDefense ? "HIDDEN" : card.Definition.CardCode,
            isFaceDownDefense ? "Bài phòng thủ úp" : card.Definition.Name,
            CardZone.FieldMonster,
            utcNow,
            summary));

        PublishLpChangeIfNeeded(session, actor, lpBefore, card.Definition.Name, utcNow);
    }

    internal void ExecuteActivateSpell(MatchSession session, ActivateSpellCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        if (actor.SpellOrTrapPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được dùng tối đa 1 lá Phép hoặc úp 1 lá Bẫy.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá Phép trong tay của bạn.");
        if (card.Definition is not SpellCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là Bài phép.");

        var oppLpBefore = opponent.LifePoints.CurrentLp;
        var actorLpBefore = actor.LifePoints.CurrentLp;

        var result = _effectResolver.ExecuteActiveEffect(new EffectExecutionContext(
            session, actor, opponent, card, cmd.TargetCardInstanceId, session.Rules, utcNow));

        actor.SendToGraveyard(card);
        actor.SpellOrTrapPlayedThisTurn = true;

        var targetHandSize = GetRefillTargetHandSize(session);
        var refilled = RefillHandToTarget(session, actor, utcNow, triggerDeckOutOnEmpty: false);
        var spellSummary = refilled > 0
            ? $"{result.SummaryVi} Rút bù ngay +{refilled} thẻ để luôn đủ {targetHandSize} lá."
            : result.SummaryVi;

        session.LastEffectVisual = new EffectVisualDto(
            session.NextEffectVisualEventId(),
            result.EffectKind,
            card.Definition.CardCode,
            card.Definition.Name,
            card.Definition.Formula,
            actor.PlayerId,
            result.TargetPlayerId,
            result.SourceSlotIndex,
            result.TargetSlotIndex,
            result.HeadlineVi ?? card.Definition.Name.ToUpperInvariant(),
            result.SummaryVi,
            result.StatDeltaText,
            utcNow);

        session.AppendLog(actor.PlayerId, "ActivateSpell", spellSummary, utcNow);
        _events.Publish(new EffectTriggeredEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.Definition.CardCode, card.Definition.Name, utcNow, spellSummary));
        PublishLpChangeIfNeeded(session, opponent, oppLpBefore, card.Definition.Name, utcNow);
        PublishLpChangeIfNeeded(session, actor, actorLpBefore, card.Definition.Name, utcNow);

        // Điện phân hoặc kỹ năng phép có thể đẩy tay vượt mức trần 6 lá -> kích hoạt pha DiscardPending!
        EnforceHandLimitAfterStateChange(session, actor, utcNow);
    }

    internal void ExecuteSetTrap(MatchSession session, SetTrapCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        if (actor.SpellOrTrapPlayedThisTurn)
            throw new MatchRuleViolationException("Mỗi lượt chỉ được dùng tối đa 1 lá Phép hoặc úp 1 lá Bẫy.");

        var card = actor.FindInHand(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá Bẫy trong tay của bạn.");
        if (card.Definition is not TrapCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là Bài bẫy.");

        var trapSlotIdx = actor.Board.PlaceSpellTrap(card, faceDown: true, cmd.FieldSlotIndex);
        actor.Hand.Remove(card);
        actor.SpellOrTrapPlayedThisTurn = true;

        var targetHandSize = GetRefillTargetHandSize(session);
        var refilled = RefillHandToTarget(session, actor, utcNow, triggerDeckOutOnEmpty: false);
        var summary = $"{actor.DisplayName} úp 1 lá Bài bẫy vào ô Phép/Bẫy #{trapSlotIdx + 1}."
            + (refilled > 0 ? $" Rút bù ngay +{refilled} thẻ để luôn đủ {targetHandSize} lá." : "");
        session.AppendLog(actor.PlayerId, "SetTrap", summary, utcNow);
        _events.Publish(new CardPlayedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.InstanceId, "HIDDEN", "Bài bẫy úp", CardZone.FieldSpellTrap, utcNow, summary));
    }

    internal void ExecuteChangePosition(MatchSession session, ChangePositionCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var card = actor.Board.FindMonster(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trên sân của bạn.");

        if (card.HasAttackedThisTurn)
            throw new MatchRuleViolationException("Không thể đổi thế Công/Thủ sau khi lá bài đã tấn công trong lượt.");
        if (card.HasChangedPositionThisTurn)
            throw new MatchRuleViolationException("Mỗi lá chỉ được đổi thế Công/Thủ tối đa 1 lần trong lượt.");

        var switchingToAttack = card.Position == BattlePosition.Defense;
        card.Position = switchingToAttack ? BattlePosition.Attack : BattlePosition.Defense;
        // Quy tắc thống nhất: khi lật từ Thủ sang Công -> luôn lật ngửa; khi chuyển từ Công (đã ngửa) sang Thủ -> giữ ngửa (không úp lại bài đã lộ danh tính!)
        card.IsFaceDown = false;
        card.HasChangedPositionThisTurn = true;

        var summary = switchingToAttack
            ? $"{actor.DisplayName} lật ngửa {card.Definition.Name} ({card.Definition.Formula}) sang thế Công."
            : $"{actor.DisplayName} chuyển {card.Definition.Name} ({card.Definition.Formula}) sang thế Thủ.";
        session.AppendLog(actor.PlayerId, "ChangePosition", summary, utcNow);
        _events.Publish(new EffectTriggeredEvent(
            Guid.NewGuid(),
            session.MatchId,
            actor.PlayerId,
            card.Definition.CardCode,
            card.Definition.Name,
            utcNow,
            summary));
    }

    internal void ExecuteSynthesize(MatchSession session, SynthesizeCompoundCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        var hadHeating = actor.HeatingActiveThisTurn;

        // Validate trước 100% — nếu có bất kỳ sai phạm nào thì ném ngoại lệ, 0 lá bị trừ (Atomic)
        var plan = _synthesisResolver.ValidateAndPlan(
            actor, cmd.RecipeCardCode, cmd.MaterialInstanceIds, cmd.BalanceCardInstanceId, cmd.FieldSlotIndex, session.Rules);

        var sacrificedNames = plan.SacrificedMaterials.Select(m => m.Definition.Formula).ToList();
        if (plan.SacrificedBalanceCard is not null)
            sacrificedNames.Add("CB-∞");

        var summoned = _synthesisResolver.ExecuteAtomic(actor, plan, cmd.Position);

        // Rút bù tức thì ngay sau khi hiến tế nguyên liệu từ tay để đảm bảo mức tay chuẩn 5 lá trước khi nhận thêm bài từ hiệu ứng hợp chất (vd NaCl)
        var targetHandSize = GetRefillTargetHandSize(session);
        var refilled = RefillHandToTarget(session, actor, utcNow, triggerDeckOutOnEmpty: false);

        var (triggerNotes, drawnCard, precipitateTriggered) = _effectResolver.ApplyOnSynthesisTriggers(
            actor, opponent, summoned, hadHeating, session.Rules);

        // Ghi nhận mở khóa hợp chất cho bộ sưu tập tài khoản người chơi
        session.RecordSynthesizedCompound(actor.PlayerId, summoned.Definition.CardCode);

        var summary = $"{actor.DisplayName} tổng hợp thành công {summoned.Definition.Name} ({summoned.Definition.Formula}) từ [{string.Join(" + ", sacrificedNames)}].";
        if (triggerNotes.Count > 0)
            summary += " " + string.Join(" ", triggerNotes);
        if (refilled > 0)
            summary += $" Rút bù ngay +{refilled} thẻ để luôn đủ {targetHandSize} lá.";

        session.LastEffectVisual = new EffectVisualDto(
            session.NextEffectVisualEventId(),
            precipitateTriggered ? "Lock" : "Synthesis",
            summoned.Definition.CardCode,
            summoned.Definition.Name,
            summoned.Definition.Formula,
            actor.PlayerId,
            actor.PlayerId,
            null,
            plan.TargetMonsterSlotIndex,
            precipitateTriggered ? "TỔNG HỢP · BẪY KẾT TỦA!" : $"TỔNG HỢP {summoned.Definition.Formula}!",
            summary,
            $"ATK {summoned.GetEffectiveAtk()} / DEF {summoned.GetEffectiveDef()}",
            utcNow);

        session.AppendLog(actor.PlayerId, "Synthesize", summary, utcNow);
        _events.Publish(new CompoundSynthesizedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, summoned.InstanceId,
            summoned.Definition.CardCode, summoned.Definition.Name, sacrificedNames,
            plan.SacrificedBalanceCard is not null, utcNow, summary));

        if (drawnCard is not null)
        {
            TriggerChallengeIfDrawn(session, actor, drawnCard, utcNow);
        }
        EnforceHandLimitAfterStateChange(session, actor, utcNow);
    }

    internal void ExecuteEnterBattlePhase(MatchSession session, EnterBattlePhaseCommand cmd, DateTime utcNow)
    {
        if (session.Turn.TurnNumber == 1 && !session.Rules.AllowFirstTurnAttack)
            throw new MatchRuleViolationException("Không thể vào pha Chiến đấu ở Lượt 1.");

        session.Turn.TransitionTo(TurnPhase.Battle);
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var summary = $"{actor.DisplayName} chuyển sang pha Chiến đấu.";
        session.AppendLog(actor.PlayerId, "EnterBattle", summary, utcNow);
        _events.Publish(new TurnChangedEvent(Guid.NewGuid(), session.MatchId, session.Turn.TurnNumber, actor.PlayerId, TurnPhase.Battle, utcNow, summary));
    }

    internal void ExecuteAttack(MatchSession session, AttackCommand cmd, DateTime utcNow)
    {
        if (session.Turn.CurrentState.Phase == TurnPhase.Action)
            session.Turn.TransitionTo(TurnPhase.Battle);

        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        var actorLpBefore = actor.LifePoints.CurrentLp;
        var oppLpBefore = opponent.LifePoints.CurrentLp;

        var outcome = _combatResolver.ResolveAttack(
            actor, opponent, cmd.AttackerInstanceId, cmd.DefenderInstanceId, session.Turn.TurnNumber, session.Rules);

        var attackerCardDto = new CombatClashCardDto(
            outcome.Attacker.InstanceId,
            outcome.Attacker.Definition.CardCode,
            outcome.Attacker.Definition.Name,
            outcome.Attacker.Definition.Formula,
            outcome.Attacker.Definition.Category,
            outcome.AttackerEffectiveAtk,
            "ATK",
            outcome.Attacker.Definition.ArtworkPath,
            IsPlayerAvatar: false);

        var defenderPos = outcome.DefenderPosition ?? outcome.Defender?.Position ?? BattlePosition.Attack;
        var defenderCardDto = outcome.Defender is not null
            ? new CombatClashCardDto(
                outcome.Defender.InstanceId,
                outcome.Defender.Definition.CardCode,
                outcome.Defender.Definition.Name,
                outcome.Defender.Definition.Formula,
                outcome.Defender.Definition.Category,
                outcome.DefenderEffectiveStat,
                defenderPos == BattlePosition.Attack ? "ATK" : "DEF",
                outcome.Defender.Definition.ArtworkPath,
                IsPlayerAvatar: false)
            : new CombatClashCardDto(
                null,
                "PLAYER",
                opponent.DisplayName,
                "TRỰC TIẾP",
                CardCategory.Element,
                opponent.LifePoints.CurrentLp,
                "LP",
                ResolveAvatarUrl(opponent.AvatarKey, "avatar-opponent"),
                IsPlayerAvatar: true);

        var headline = outcome.IsDirectAttack
            ? "TẤN CÔNG TRỰC TIẾP!"
            : outcome.DamageToAttackerLp > 0 && outcome.DamageToDefenderLp == 0
                ? (defenderPos == BattlePosition.Defense && outcome.DefenderDestroyed
                    ? "PHẢN ĐÒN · HẾT THỦ!"
                    : "PHẢN ĐÒN!")
                : outcome.DamageToDefenderLp == 0 && outcome.DamageToAttackerLp == 0 && outcome.DefenderDestroyed
                    ? "HÒA CHỈ SỐ!"
                    : "TẤN CÔNG!";

        session.LastCombatClash = new CombatClashDto(
            session.NextCombatEventId(),
            session.Turn.TurnNumber,
            actor.PlayerId,
            actor.DisplayName,
            opponent.PlayerId,
            opponent.DisplayName,
            outcome.IsDirectAttack,
            attackerCardDto,
            defenderCardDto,
            outcome.DamageToDefenderLp,
            outcome.DamageToAttackerLp,
            opponent.LifePoints.CurrentLp,
            actor.LifePoints.CurrentLp,
            outcome.AttackerDestroyed,
            outcome.DefenderDestroyed,
            headline,
            outcome.SummaryVi,
            utcNow);

        session.AppendLog(actor.PlayerId, "Attack", outcome.SummaryVi, utcNow);
        _events.Publish(new CombatResolvedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.Attacker.InstanceId,
            outcome.Defender?.InstanceId, outcome.IsDirectAttack, outcome.DamageToAttackerLp,
            outcome.DamageToDefenderLp, outcome.AttackerDestroyed, outcome.DefenderDestroyed,
            utcNow, outcome.SummaryVi));

        PublishLpChangeIfNeeded(session, actor, actorLpBefore, "Chiến đấu", utcNow);
        PublishLpChangeIfNeeded(session, opponent, oppLpBefore, "Chiến đấu", utcNow);
    }

    internal void ExecuteActivateChallenge(MatchSession session, ActivateChallengeCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        CardInstance? card = null;
        if (cmd.CardInstanceId == Guid.Empty || (actor.DedicatedChallengeCard is not null && cmd.CardInstanceId == actor.DedicatedChallengeCard.InstanceId))
        {
            card = actor.DedicatedChallengeCard;
        }
        card ??= actor.FindInHand(cmd.CardInstanceId) ?? actor.DedicatedChallengeCard;

        if (card is null)
            throw new MatchRuleViolationException("Không tìm thấy lá Thử Thách của bạn.");
        if (card.Definition is not ChallengeCard chCard)
            throw new MatchRuleViolationException($"Lá '{card.Definition.Name}' không phải là lá Thử Thách.");

        var question = PickQuestionForChallenge(session, chCard);
        var active = _questionResolver.OpenChallenge(actor, card, question, _random, utcNow, session.Rules, triggeredOnDraw: false);
        session.ActiveChallenge = active;
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        session.Turn.TransitionTo(TurnPhase.ChallengePending);

        var remaining = Math.Max(0, session.Rules.MaxChallengesPerMatch - actor.ChallengesUsedThisMatch);
        var summary = $"{actor.DisplayName} kích hoạt {chCard.Name} ({actor.ChallengesUsedThisMatch}/{session.Rules.MaxChallengesPerMatch} lần, còn {remaining}) — mở câu hỏi {question.QuestionCode} (20s).";
        session.AppendLog(actor.PlayerId, "ActivateChallenge", summary, utcNow);
        _events.Publish(new ChallengeOpenedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, question.QuestionCode, utcNow, summary));
    }

    private QuestionDefinition PickQuestionForChallenge(MatchSession session, ChallengeCard chCard)
    {
        if (!string.IsNullOrWhiteSpace(chCard.LinkedQuestionCode))
        {
            var fixedQ = _deckProvider.GetQuestionByCode(chCard.LinkedQuestionCode);
            session.MarkQuestionUsed(fixedQ.QuestionCode);
            return fixedQ;
        }

        var allQuestions = _deckProvider.GetAllQuestions();
        if (allQuestions.Count == 0)
            throw new InvalidCardDataException("Ngân hàng câu hỏi đang trống.");

        var available = allQuestions.Where(q => !session.HasUsedQuestion(q.QuestionCode)).ToList();
        if (available.Count == 0)
        {
            session.ResetUsedQuestions();
            available = allQuestions.ToList();
        }

        var chosen = available[_random.NextInt(0, available.Count)];
        session.MarkQuestionUsed(chosen.QuestionCode);
        return chosen;
    }

    private void TriggerChallengeIfDrawn(MatchSession session, PlayerMatchState actor, CardInstance drawn, DateTime utcNow)
    {
        if (drawn.Definition is not ChallengeCard chCard)
            return;
        if (session.Status != MatchStatus.InProgress || session.ActiveChallenge is { IsResolved: false })
            return;

        var question = PickQuestionForChallenge(session, chCard);
        var active = _questionResolver.OpenChallenge(actor, drawn, question, _random, utcNow, session.Rules, triggeredOnDraw: true);
        session.ActiveChallenge = active;
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        session.Turn.TransitionTo(TurnPhase.ChallengePending);

        var summary = $"{actor.DisplayName} rút trúng lá {chCard.Name}! Tự động mở câu hỏi {question.QuestionCode} (1 trong {_deckProvider.GetAllQuestions().Count} câu hỏi, trả lời đúng +{question.RewardLp} LP).";
        session.AppendLog(actor.PlayerId, "ChallengeDrawn", summary, utcNow);
        _events.Publish(new ChallengeOpenedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, question.QuestionCode, utcNow, summary));
    }

    internal void ExecuteAnswerChallenge(MatchSession session, AnswerChallengeCommand cmd, DateTime utcNow)
    {
        var active = session.ActiveChallenge
            ?? throw new MatchRuleViolationException("Hiện không có câu hỏi Thử Thách nào đang mở.");
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var lpBefore = actor.LifePoints.CurrentLp;

        var outcome = _questionResolver.ResolveAnswer(actor, active, cmd.SelectedOptionKey, utcNow, session.Rules);
        session.LastChallengeOutcome = outcome;
        session.LastChallengeOutcomePlayerId = actor.PlayerId;
        session.ActiveChallenge = null;
        session.Turn.TransitionTo(TurnPhase.Action);
        EnforceHandLimitAfterStateChange(session, actor, utcNow);

        if (outcome.IsCorrect && outcome.RewardedLp > 0)
        {
            session.LastEffectVisual = new EffectVisualDto(
                session.NextEffectVisualEventId(),
                "Heal",
                "HC22-037",
                "Thử Thách Hóa Học",
                "ABCD",
                actor.PlayerId,
                actor.PlayerId,
                null,
                null,
                "THỬ THÁCH CHÍNH XÁC!",
                $"Trả lời đúng {outcome.QuestionCode}: +{outcome.RewardedLp} LP",
                $"+{outcome.RewardedLp} LP",
                utcNow);
        }

        var summary = outcome.IsCorrect
            ? $"{actor.DisplayName} trả lời ĐÚNG câu hỏi {outcome.QuestionCode}: hồi +{outcome.RewardedLp} LP!"
            : outcome.TimedOut
                ? $"{actor.DisplayName} hết 20 giây câu hỏi {outcome.QuestionCode}: 0 LP thưởng."
                : $"{actor.DisplayName} trả lời sai câu hỏi {outcome.QuestionCode}: 0 LP thưởng.";

        session.AppendLog(actor.PlayerId, "AnswerChallenge", summary, utcNow);
        _events.Publish(new ChallengeResolvedEvent(
            Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.QuestionCode,
            outcome.IsCorrect, outcome.TimedOut, outcome.RewardedLp, utcNow, summary));

        PublishLpChangeIfNeeded(session, actor, lpBefore, "Thử Thách Hóa học", utcNow);
    }

    internal void ExecuteActivateCardEffect(MatchSession session, ActivateCardEffectCommand cmd, DateTime utcNow)
    {
        var actor = session.GetPlayer(cmd.ActorPlayerId);
        var opponent = session.GetOpponent(cmd.ActorPlayerId);
        var card = actor.Board.FindMonster(cmd.CardInstanceId)
            ?? throw new MatchRuleViolationException("Không tìm thấy lá bài trên sân của bạn để kích hoạt hiệu ứng.");

        var result = _effectResolver.ExecuteActiveEffect(new EffectExecutionContext(
            session, actor, opponent, card, cmd.TargetCardInstanceId, session.Rules, utcNow));

        session.LastEffectVisual = new EffectVisualDto(
            session.NextEffectVisualEventId(),
            result.EffectKind,
            card.Definition.CardCode,
            card.Definition.Name,
            card.Definition.Formula,
            actor.PlayerId,
            result.TargetPlayerId,
            result.SourceSlotIndex,
            result.TargetSlotIndex,
            result.HeadlineVi ?? card.Definition.Name.ToUpperInvariant(),
            result.SummaryVi,
            result.StatDeltaText,
            utcNow);

        session.AppendLog(actor.PlayerId, "CardEffect", result.SummaryVi, utcNow);
        _events.Publish(new EffectTriggeredEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, card.Definition.CardCode, card.Definition.Name, utcNow, result.SummaryVi));
        EnforceHandLimitAfterStateChange(session, actor, utcNow);
    }

    internal void ExecuteEndTurn(MatchSession session, EndTurnCommand cmd, DateTime utcNow)
    {
        session.LastChallengeOutcome = null;
        session.LastChallengeOutcomePlayerId = null;
        FinishCurrentTurnAndAdvance(session, utcNow, timedOut: false);
    }

    internal void ExecuteSurrender(MatchSession session, SurrenderCommand cmd, DateTime utcNow)
    {
        var loser = session.GetPlayer(cmd.ActorPlayerId);
        var winner = session.GetOpponent(cmd.ActorPlayerId);
        FinishMatch(session, winner.PlayerId, MatchEndReason.Surrender, utcNow, $"{loser.DisplayName} đã đầu hàng. {winner.DisplayName} giành chiến thắng!");
    }

    public void ForceDisconnectForfeit(MatchSession session, Guid disconnectedPlayerId, DateTime utcNow)
    {
        if (session.Status == MatchStatus.Finished) return;
        var winner = session.GetOpponent(disconnectedPlayerId);
        var loser = session.GetPlayer(disconnectedPlayerId);
        FinishMatch(session, winner.PlayerId, MatchEndReason.DisconnectForfeit, utcNow, $"{loser.DisplayName} mất kết nối quá thời gian cho phép. {winner.DisplayName} thắng.");
    }

    /// <summary>
    /// Kiểm tra & xử lý đồng hồ trận đấu (nếu có giới hạn), đồng hồ câu hỏi 20s và đồng hồ lượt.
    /// </summary>
    public bool ProcessTimeouts(MatchSession session, DateTime utcNow)
    {
        if (session.Status != MatchStatus.InProgress)
            return false;

        var changed = false;

        // 1. Hết tổng thời gian trận đấu (chỉ áp dụng khi MaxMatchDurationSeconds > 0)
        if (session.Turn.IsMatchTimeExpired(utcNow, session.Rules))
        {
            ResolveMatchTimeLimitWinner(session, utcNow);
            return true;
        }

        // 2. Hết 20 giây câu hỏi Thử Thách
        if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved && utcNow >= session.ActiveChallenge.ExpiresAtUtc)
        {
            var actor = session.GetPlayer(session.ActiveChallenge.PlayerId);
            var outcome = _questionResolver.ResolveAnswer(actor, session.ActiveChallenge, null, utcNow, session.Rules);
            session.LastChallengeOutcome = outcome;
            session.LastChallengeOutcomePlayerId = actor.PlayerId;
            session.ActiveChallenge = null;
            session.Turn.TransitionTo(TurnPhase.Action);
            EnforceHandLimitAfterStateChange(session, actor, utcNow);
            session.Version++;
            var summary = $"{actor.DisplayName} hết 20 giây câu hỏi Thử Thách: 0 LP thưởng.";
            session.AppendLog(actor.PlayerId, "ChallengeTimeout", summary, utcNow);
            _events.Publish(new ChallengeResolvedEvent(Guid.NewGuid(), session.MatchId, actor.PlayerId, outcome.QuestionCode, false, true, 0, utcNow, summary));
            changed = true;
        }

        // 3. Hết thời gian lượt -> xử lý thao tác chờ (bỏ bài thừa nếu còn, đóng challenge) và chuyển lượt
        if (session.Turn.GetTurnRemainingSeconds(utcNow, session.Rules) <= 0)
        {
            var current = session.GetPlayer(session.Turn.ActivePlayerId);
            if (session.ActiveChallenge is not null && !session.ActiveChallenge.IsResolved)
            {
                var actor = session.GetPlayer(session.ActiveChallenge.PlayerId);
                session.LastChallengeOutcome = _questionResolver.ResolveAnswer(actor, session.ActiveChallenge, null, utcNow, session.Rules);
                session.LastChallengeOutcomePlayerId = actor.PlayerId;
                session.ActiveChallenge = null;
            }

            // Nếu hết giờ mà vẫn vượt quá mức trần 6 lá trên tay -> tự động bỏ lá cũ nhất cho đến khi còn đúng mức trần
            while (current.Hand.Count > session.Rules.MaxHandSize)
            {
                var oldest = current.GetOldestHandCard();
                if (oldest is null) break;
                current.SendToGraveyard(oldest);
                session.AppendLog(current.PlayerId, "TimeoutDiscard",
                    $"Hết giờ lượt — hệ thống tự bỏ lá cũ nhất {oldest.Definition.Name} ({oldest.Definition.Formula}) để giữ đúng mức trần tối đa {session.Rules.MaxHandSize} lá.",
                    utcNow);
            }

            FinishCurrentTurnAndAdvance(session, utcNow, timedOut: true);
            session.Version++;
            changed = true;
        }

        return changed;
    }

    private void FinishCurrentTurnAndAdvance(MatchSession session, DateTime utcNow, bool timedOut)
    {
        var current = session.GetPlayer(session.Turn.ActivePlayerId);

        // Nếu đang ở pha Bỏ bài thừa cuối lượt (đã nhận +1 lá cuối lượt trước đó) và hết giờ -> hoàn tất chuyển lượt ngay, không phát thêm lá thứ 2
        if (session.Turn.CurrentState.Phase == TurnPhase.DiscardPending
            && session.Turn.ReturnPhaseAfterDiscard == TurnPhase.End)
        {
            CompleteTurnAdvanceAfterDraw(session, utcNow, timedOut, refilledCount: 0, endTurnBonusDrawn: false, afterEndTurnDiscard: true);
            return;
        }

        // 1. Bảo đảm người vừa kết thúc lượt không dưới mức tay chuẩn 5 lá (nếu tay < 5 mà hết Main Deck -> xử DeckOut)
        var refilledCount = RefillHandToTarget(session, current, utcNow, triggerDeckOutOnEmpty: true);
        if (session.Status == MatchStatus.Finished)
            return;

        // 2. Luật bổ sung: sau mỗi lượt đánh, phát thêm ngay +1 lá bài từ Main Deck cho người chơi vừa kết thúc lượt
        var endTurnDrawn = current.DrawTopCard();
        if (endTurnDrawn is null)
        {
            ResolveDeckOutWinner(session, current, utcNow);
            return;
        }

        // 3. Nếu lá phát thêm làm tay bài vượt quá mức trần 6 lá -> kích hoạt ngay pha Bỏ bài thừa trước khi chuyển lượt
        if (current.Hand.Count > session.Rules.MaxHandSize)
        {
            if (timedOut)
            {
                while (current.Hand.Count > session.Rules.MaxHandSize)
                {
                    var oldest = current.GetOldestHandCard();
                    if (oldest is null) break;
                    current.SendToGraveyard(oldest);
                    session.AppendLog(current.PlayerId, "TimeoutDiscard",
                        $"Hết giờ lượt sau khi phát +1 lá cuối lượt — hệ thống tự bỏ lá cũ nhất {oldest.Definition.Name} ({oldest.Definition.Formula}) để giữ đúng mức trần {session.Rules.MaxHandSize} lá.",
                        utcNow);
                }
            }
            else
            {
                session.Turn.EnterDiscardPending(TurnPhase.End);
                var excess = current.Hand.Count - session.Rules.MaxHandSize;
                var summary = $"{current.DisplayName} kết thúc lượt và được phát thêm +1 lá bài ({current.Hand.Count}/{session.Rules.MaxHandSize} lá) — kích hoạt pha Bỏ bài thừa: chọn bỏ {excess} lá vào Mộ (hoặc xác nhận lá cũ nhất được hệ thống đề xuất) để hoàn tất chuyển lượt.";
                session.AppendLog(current.PlayerId, "DiscardPhaseTriggered", summary, utcNow);
                return;
            }
        }

        CompleteTurnAdvanceAfterDraw(session, utcNow, timedOut, refilledCount, endTurnBonusDrawn: true, afterEndTurnDiscard: false);
    }

    private void CompleteTurnAdvanceAfterDraw(
        MatchSession session,
        DateTime utcNow,
        bool timedOut,
        int refilledCount,
        bool endTurnBonusDrawn,
        bool afterEndTurnDiscard)
    {
        var current = session.GetPlayer(session.Turn.ActivePlayerId);
        var next = session.GetOpponent(session.Turn.ActivePlayerId);

        current.TickEndOfTurn(wasActivePlayer: true);
        next.TickEndOfTurn(wasActivePlayer: false);

        // Bảo đảm người nhận lượt tới đủ tối thiểu 5 lá nếu trước đó bị giảm tay bài
        RefillHandToTarget(session, next, utcNow, triggerDeckOutOnEmpty: false);

        session.Turn.AdvanceTurn(next.PlayerId, utcNow);
        next.StartNewTurnReset();
        current.ResetOpponentTurnDefenses();

        var targetHandSize = GetRefillTargetHandSize(session);
        var prefix = timedOut ? $"Hết {session.Rules.TurnTimeLimitSeconds} giây — tự động chuyển lượt. " : "";
        string drawDesc;
        if (afterEndTurnDiscard)
        {
            drawDesc = $"sau khi hoàn tất bỏ bài thừa (tay còn {current.Hand.Count}/{session.Rules.MaxHandSize} lá)";
        }
        else if (endTurnBonusDrawn)
        {
            drawDesc = refilledCount > 0
                ? $"rút bù +{refilledCount} lá về {targetHandSize} và nhận thêm +1 lá cuối lượt (tay hiện có {current.Hand.Count}/{session.Rules.MaxHandSize} lá)"
                : $"và nhận thêm +1 lá bài cuối lượt (tay hiện có {current.Hand.Count}/{session.Rules.MaxHandSize} lá)";
        }
        else
        {
            drawDesc = $"(tay hiện có {current.Hand.Count}/{session.Rules.MaxHandSize} lá)";
        }

        var summary = $"{prefix}{current.DisplayName} kết thúc lượt {drawDesc}. Bắt đầu Lượt {session.Turn.TurnNumber}: lượt của {next.DisplayName}.";
        session.AppendLog(current.PlayerId, timedOut ? "TurnTimeout" : "EndTurn", summary, utcNow);
        _events.Publish(new TurnChangedEvent(Guid.NewGuid(), session.MatchId, session.Turn.TurnNumber, next.PlayerId, TurnPhase.Action, utcNow, summary));

        // Nếu người nhận lượt đang vượt quá mức trần 6 lá trên tay (do hiệu ứng từ lượt trước) -> kích hoạt pha DiscardPending
        EnforceHandLimitAfterStateChange(session, next, utcNow);
    }

    private void CheckLifePointVictory(MatchSession session, DateTime utcNow)
    {
        if (session.Status == MatchStatus.Finished) return;

        var p1Zero = session.Player1.LifePoints.IsDepleted;
        var p2Zero = session.Player2.LifePoints.IsDepleted;

        if (p1Zero && p2Zero)
            FinishMatch(session, null, MatchEndReason.LifePointsZero, utcNow, "Cả hai người chơi cùng về 0 LP — Kết quả HÒA!");
        else if (p1Zero)
            FinishMatch(session, session.Player2.PlayerId, MatchEndReason.LifePointsZero, utcNow, $"{session.Player1.DisplayName} về 0 LP. {session.Player2.DisplayName} chiến thắng!");
        else if (p2Zero)
            FinishMatch(session, session.Player1.PlayerId, MatchEndReason.LifePointsZero, utcNow, $"{session.Player2.DisplayName} về 0 LP. {session.Player1.DisplayName} chiến thắng!");
    }

    private void ResolveDeckOutWinner(MatchSession session, PlayerMatchState emptyDeckPlayer, DateTime utcNow)
    {
        var p1Lp = session.Player1.LifePoints.CurrentLp;
        var p2Lp = session.Player2.LifePoints.CurrentLp;
        Guid? winner = p1Lp > p2Lp ? session.Player1.PlayerId : (p2Lp > p1Lp ? session.Player2.PlayerId : null);
        var winnerText = winner is null ? "HÒA (LP bằng nhau)" : $"{session.GetPlayer(winner.Value).DisplayName} thắng theo LP cao hơn";
        FinishMatch(session, winner, MatchEndReason.DeckOut, utcNow, $"{emptyDeckPlayer.DisplayName} hết Main Deck — {winnerText}.");
    }

    private void ResolveMatchTimeLimitWinner(MatchSession session, DateTime utcNow)
    {
        var mins = Math.Max(1, session.Rules.MaxMatchDurationSeconds / 60);
        var p1Lp = session.Player1.LifePoints.CurrentLp;
        var p2Lp = session.Player2.LifePoints.CurrentLp;
        Guid? winner;
        string detail;

        if (p1Lp != p2Lp)
        {
            winner = p1Lp > p2Lp ? session.Player1.PlayerId : session.Player2.PlayerId;
            detail = $"Hết {mins} phút: {session.GetPlayer(winner.Value).DisplayName} thắng theo LP ({p1Lp} vs {p2Lp}).";
        }
        else
        {
            var p1Atk = session.Player1.GetTotalFieldAtk(session.Player2, session.Rules);
            var p2Atk = session.Player2.GetTotalFieldAtk(session.Player1, session.Rules);
            if (p1Atk != p2Atk)
            {
                winner = p1Atk > p2Atk ? session.Player1.PlayerId : session.Player2.PlayerId;
                detail = $"Hết {mins} phút (hòa LP {p1Lp}): {session.GetPlayer(winner.Value).DisplayName} thắng theo tổng ATK sân ({p1Atk} vs {p2Atk}).";
            }
            else
            {
                winner = null;
                detail = $"Hết {mins} phút: hòa cả LP ({p1Lp}) và tổng ATK sân ({p1Atk}) — Kết quả HÒA!";
            }
        }

        FinishMatch(session, winner, MatchEndReason.MatchTimeLimit, utcNow, detail);
    }

    private void FinishMatch(MatchSession session, Guid? winnerId, MatchEndReason reason, DateTime utcNow, string summaryVi)
    {
        session.Status = MatchStatus.Finished;
        session.WinnerPlayerId = winnerId;
        session.EndReason = reason;
        session.EndedAtUtc = utcNow;
        session.Turn.TransitionTo(TurnPhase.Finished);
        session.Version++;
        session.AppendLog(Guid.Empty, "MatchEnd", summaryVi, utcNow);

        _events.Publish(new MatchEndedEvent(
            Guid.NewGuid(), session.MatchId, winnerId, reason,
            session.Player1.LifePoints.CurrentLp, session.Player2.LifePoints.CurrentLp,
            session.Turn.TurnNumber, utcNow, summaryVi));
    }

    private void PublishLpChangeIfNeeded(MatchSession session, PlayerMatchState player, int beforeLp, string reasonVi, DateTime utcNow)
    {
        var afterLp = player.LifePoints.CurrentLp;
        if (afterLp == beforeLp) return;
        var delta = afterLp - beforeLp;
        var sign = delta > 0 ? "+" : "";
        _events.Publish(new LifePointsChangedEvent(
            Guid.NewGuid(), session.MatchId, player.PlayerId, beforeLp, afterLp, delta, reasonVi, utcNow,
            $"{player.DisplayName}: {sign}{delta} LP ({beforeLp} → {afterLp})."));
    }

    private static string ResolveAvatarUrl(string? avatarKey, string fallback)
    {
        if (string.IsNullOrWhiteSpace(avatarKey))
            return $"/assets/arena/{fallback}.png";
        if (avatarKey.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || avatarKey.StartsWith("/", StringComparison.Ordinal))
            return avatarKey;
        return $"/assets/arena/{avatarKey}.png";
    }
}
