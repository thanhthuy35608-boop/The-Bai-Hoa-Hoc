using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Events;

/// <summary>
/// GoF Observer Pattern (Cầu nối TV1 ↔ TV2):
/// Core (TV1) phát sự kiện qua IGameEventPublisher; các Observer tầng ngoài của TV2 (Realtime, History, Audio) đăng ký lắng nghe.
/// </summary>
public sealed class MatchEventPublisher : IGameEventPublisher
{
    private readonly List<IMatchObserver> _observers = new();
    private readonly object _sync = new();

    public int SubscriberCount
    {
        get { lock (_sync) return _observers.Count; }
    }

    public void Subscribe(IMatchObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        lock (_sync)
        {
            if (!_observers.Contains(observer))
                _observers.Add(observer);
        }
    }

    public void Unsubscribe(IMatchObserver observer)
    {
        if (observer is null) return;
        lock (_sync)
        {
            _observers.Remove(observer);
        }
    }

    public void Publish(IGameEvent gameEvent)
    {
        ArgumentNullException.ThrowIfNull(gameEvent);
        List<IMatchObserver> snapshot;
        lock (_sync)
        {
            snapshot = new List<IMatchObserver>(_observers);
        }

        foreach (var observer in snapshot)
            observer.OnGameEvent(gameEvent);
    }

    public void ClearSubscribers()
    {
        lock (_sync)
        {
            _observers.Clear();
        }
    }
}
