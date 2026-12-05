namespace ChemistryCardGame.Contracts;

/// <summary>
/// Hợp đồng Sự kiện Miền (Observer Pattern cầu nối TV1 ↔ TV2).
/// TV1 phát sự kiện từ Core; TV2 (SignalR, Audio, History, Stats) lắng nghe mà không tạo phụ thuộc ngược.
/// </summary>
public interface IGameEvent
{
    Guid EventId { get; }
    Guid MatchId { get; }
    DateTime OccurredAtUtc { get; }
    string EventType { get; }
    string SummaryVi { get; }
}

public sealed record MatchStartedEvent(
    Guid EventId,
    Guid MatchId,
    Guid Player1Id,
    Guid Player2Id,
    Guid FirstPlayerId,
    MatchMode Mode,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(MatchStartedEvent);
}

public sealed record TurnChangedEvent(
    Guid EventId,
    Guid MatchId,
    int TurnNumber,
    Guid ActivePlayerId,
    TurnPhase Phase,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(TurnChangedEvent);
}

public sealed record CardPlayedEvent(
    Guid EventId,
    Guid MatchId,
    Guid PlayerId,
    Guid CardInstanceId,
    string CardCode,
    string CardName,
    CardZone DestinationZone,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(CardPlayedEvent);
}

public sealed record CompoundSynthesizedEvent(
    Guid EventId,
    Guid MatchId,
    Guid PlayerId,
    Guid CompoundInstanceId,
    string CompoundCode,
    string CompoundName,
    IReadOnlyList<string> SacrificedCardNames,
    bool UsedBalanceCard,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(CompoundSynthesizedEvent);
}

public sealed record CombatResolvedEvent(
    Guid EventId,
    Guid MatchId,
    Guid AttackerPlayerId,
    Guid AttackerInstanceId,
    Guid? DefenderInstanceId,
    bool IsDirectAttack,
    int DamageToAttacker,
    int DamageToDefender,
    bool AttackerDestroyed,
    bool DefenderDestroyed,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(CombatResolvedEvent);
}

public sealed record LifePointsChangedEvent(
    Guid EventId,
    Guid MatchId,
    Guid PlayerId,
    int PreviousLp,
    int NewLp,
    int Delta,
    string ReasonVi,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(LifePointsChangedEvent);
}

public sealed record EffectTriggeredEvent(
    Guid EventId,
    Guid MatchId,
    Guid ActorPlayerId,
    string CardCode,
    string CardName,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(EffectTriggeredEvent);
}

public sealed record ChallengeOpenedEvent(
    Guid EventId,
    Guid MatchId,
    Guid PlayerId,
    string QuestionCode,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(ChallengeOpenedEvent);
}

public sealed record ChallengeResolvedEvent(
    Guid EventId,
    Guid MatchId,
    Guid PlayerId,
    string QuestionCode,
    bool IsCorrect,
    bool TimedOut,
    int RewardedLp,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(ChallengeResolvedEvent);
}

public sealed record MatchEndedEvent(
    Guid EventId,
    Guid MatchId,
    Guid? WinnerPlayerId,
    MatchEndReason Reason,
    int FinalLpP1,
    int FinalLpP2,
    int TotalTurns,
    DateTime OccurredAtUtc,
    string SummaryVi) : IGameEvent
{
    public string EventType => nameof(MatchEndedEvent);
}

public interface IMatchObserver
{
    void OnGameEvent(IGameEvent gameEvent);
}

public interface IGameEventPublisher
{
    void Subscribe(IMatchObserver observer);
    void Unsubscribe(IMatchObserver observer);
    void Publish(IGameEvent gameEvent);
    void ClearSubscribers();
}
