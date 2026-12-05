using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// GoF Command Pattern (TV1): đóng gói mọi thao tác người chơi kèm ActionId chống lặp & nhật ký trận.
/// </summary>
public interface IGameCommand
{
    Guid ActionId { get; }
    Guid ActorPlayerId { get; }
    GameCommandType CommandType { get; }
    void Execute(MatchSession session, RuleEngine engine, DateTime utcNow);
}

public abstract class GameCommandBase : IGameCommand
{
    public Guid ActionId { get; }
    public Guid ActorPlayerId { get; }
    public abstract GameCommandType CommandType { get; }

    protected GameCommandBase(Guid actionId, Guid actorPlayerId)
    {
        ActionId = actionId == Guid.Empty ? Guid.NewGuid() : actionId;
        ActorPlayerId = actorPlayerId;
    }

    public abstract void Execute(MatchSession session, RuleEngine engine, DateTime utcNow);
}

public sealed class PlayElementCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public BattlePosition Position { get; }
    public int? FieldSlotIndex { get; }
    public override GameCommandType CommandType => GameCommandType.PlayElement;

    public PlayElementCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId, BattlePosition position, int? fieldSlotIndex)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
        Position = position;
        FieldSlotIndex = fieldSlotIndex;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecutePlayElement(session, this, utcNow);
}

public sealed class ActivateSpellCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public Guid? TargetCardInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.ActivateSpell;

    public ActivateSpellCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId, Guid? targetCardInstanceId)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
        TargetCardInstanceId = targetCardInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteActivateSpell(session, this, utcNow);
}

public sealed class SetTrapCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public int? FieldSlotIndex { get; }
    public override GameCommandType CommandType => GameCommandType.SetTrap;

    public SetTrapCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId, int? fieldSlotIndex = null)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
        FieldSlotIndex = fieldSlotIndex;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteSetTrap(session, this, utcNow);
}

public sealed class ChangePositionCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.ChangePosition;

    public ChangePositionCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteChangePosition(session, this, utcNow);
}

public sealed class SynthesizeCompoundCommand : GameCommandBase
{
    public string RecipeCardCode { get; }
    public IReadOnlyList<Guid> MaterialInstanceIds { get; }
    public Guid? BalanceCardInstanceId { get; }
    public BattlePosition Position { get; }
    public int? FieldSlotIndex { get; }
    public override GameCommandType CommandType => GameCommandType.SynthesizeCompound;

    public SynthesizeCompoundCommand(
        Guid actionId, Guid actorPlayerId, string recipeCardCode,
        IReadOnlyList<Guid> materialInstanceIds, Guid? balanceCardInstanceId,
        BattlePosition position, int? fieldSlotIndex)
        : base(actionId, actorPlayerId)
    {
        RecipeCardCode = recipeCardCode;
        MaterialInstanceIds = materialInstanceIds;
        BalanceCardInstanceId = balanceCardInstanceId;
        Position = position;
        FieldSlotIndex = fieldSlotIndex;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteSynthesize(session, this, utcNow);
}

public sealed class AttackCommand : GameCommandBase
{
    public Guid AttackerInstanceId { get; }
    public Guid? DefenderInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.Attack;

    public AttackCommand(Guid actionId, Guid actorPlayerId, Guid attackerInstanceId, Guid? defenderInstanceId)
        : base(actionId, actorPlayerId)
    {
        AttackerInstanceId = attackerInstanceId;
        DefenderInstanceId = defenderInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteAttack(session, this, utcNow);
}

public sealed class ActivateChallengeCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.ActivateChallenge;

    public ActivateChallengeCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteActivateChallenge(session, this, utcNow);
}

public sealed class AnswerChallengeCommand : GameCommandBase
{
    public string SelectedOptionKey { get; }
    public override GameCommandType CommandType => GameCommandType.AnswerChallenge;

    public AnswerChallengeCommand(Guid actionId, Guid actorPlayerId, string selectedOptionKey)
        : base(actionId, actorPlayerId)
    {
        SelectedOptionKey = selectedOptionKey;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteAnswerChallenge(session, this, utcNow);
}

public sealed class ActivateCardEffectCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public Guid? TargetCardInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.ActivateCardEffect;

    public ActivateCardEffectCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId, Guid? targetCardInstanceId)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
        TargetCardInstanceId = targetCardInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteActivateCardEffect(session, this, utcNow);
}

public sealed class DiscardCardCommand : GameCommandBase
{
    public Guid CardInstanceId { get; }
    public override GameCommandType CommandType => GameCommandType.DiscardCard;

    public DiscardCardCommand(Guid actionId, Guid actorPlayerId, Guid cardInstanceId)
        : base(actionId, actorPlayerId)
    {
        CardInstanceId = cardInstanceId;
    }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteDiscardCard(session, this, utcNow);
}

public sealed class EnterBattlePhaseCommand : GameCommandBase
{
    public override GameCommandType CommandType => GameCommandType.EnterBattlePhase;
    public EnterBattlePhaseCommand(Guid actionId, Guid actorPlayerId) : base(actionId, actorPlayerId) { }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteEnterBattlePhase(session, this, utcNow);
}

public sealed class EndTurnCommand : GameCommandBase
{
    public override GameCommandType CommandType => GameCommandType.EndTurn;
    public EndTurnCommand(Guid actionId, Guid actorPlayerId) : base(actionId, actorPlayerId) { }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteEndTurn(session, this, utcNow);
}

public sealed class SurrenderCommand : GameCommandBase
{
    public override GameCommandType CommandType => GameCommandType.Surrender;
    public SurrenderCommand(Guid actionId, Guid actorPlayerId) : base(actionId, actorPlayerId) { }

    public override void Execute(MatchSession session, RuleEngine engine, DateTime utcNow) =>
        engine.ExecuteSurrender(session, this, utcNow);
}

public static class GameCommandFactory
{
    public static IGameCommand FromDto(Guid actorPlayerId, CommandRequestDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        return dto.CommandType switch
        {
            GameCommandType.PlayElement => new PlayElementCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu mã bản sao lá bài cần đặt."),
                dto.PreferredPosition, dto.FieldSlotIndex),

            GameCommandType.ActivateSpell => new ActivateSpellCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu mã bản sao lá Bài phép."),
                dto.TargetCardInstanceId),

            GameCommandType.SetTrap => new SetTrapCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu mã bản sao lá Bài bẫy."),
                dto.FieldSlotIndex),

            GameCommandType.ChangePosition => new ChangePositionCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu mã bản sao lá bài cần đổi thế.")),

            GameCommandType.SynthesizeCompound => new SynthesizeCompoundCommand(
                dto.ActionId, actorPlayerId,
                dto.RecipeCardCode ?? throw new MatchRuleViolationException("Thiếu mã công thức Hợp chất cần tổng hợp."),
                dto.MaterialInstanceIds ?? Array.Empty<Guid>(),
                dto.BalanceCardInstanceId,
                dto.PreferredPosition,
                dto.FieldSlotIndex),

            GameCommandType.Attack => new AttackCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu lá bài tấn công."),
                dto.TargetCardInstanceId),

            GameCommandType.ActivateChallenge => new ActivateChallengeCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? Guid.Empty),

            GameCommandType.AnswerChallenge => new AnswerChallengeCommand(
                dto.ActionId, actorPlayerId,
                dto.SelectedOptionKey ?? string.Empty),

            GameCommandType.ActivateCardEffect => new ActivateCardEffectCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Thiếu lá bài cần kích hoạt hiệu ứng."),
                dto.TargetCardInstanceId),

            GameCommandType.DiscardCard => new DiscardCardCommand(
                dto.ActionId, actorPlayerId,
                dto.CardInstanceId ?? throw new MatchRuleViolationException("Vui lòng chọn lá bài trên tay cần bỏ vào Mộ.")),

            GameCommandType.EnterBattlePhase => new EnterBattlePhaseCommand(dto.ActionId, actorPlayerId),
            GameCommandType.EndTurn => new EndTurnCommand(dto.ActionId, actorPlayerId),
            GameCommandType.Surrender => new SurrenderCommand(dto.ActionId, actorPlayerId),
            _ => throw new MatchRuleViolationException($"Lệnh không được hỗ trợ: {dto.CommandType}.")
        };
    }
}
