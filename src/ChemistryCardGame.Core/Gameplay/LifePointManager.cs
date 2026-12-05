using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Gameplay;

/// <summary>
/// Quản lý điểm gốc LP với bất biến chặt: 0 <= CurrentLp <= MaxLp (5.000 LP).
/// </summary>
public sealed class LifePointManager
{
    public int CurrentLp { get; private set; }
    public int MaxLp { get; }
    public int MinLp { get; }
    public bool IsDepleted => CurrentLp <= MinLp;

    public LifePointManager(int startingLp = 4000, int maxLp = 5000, int minLp = 0)
    {
        if (maxLp <= minLp)
            throw new ArgumentOutOfRangeException(nameof(maxLp));
        MaxLp = maxLp;
        MinLp = minLp;
        CurrentLp = Math.Clamp(startingLp, MinLp, MaxLp);
    }

    public int ApplyDamage(int amount)
    {
        if (amount < 0)
            throw new MatchRuleViolationException("Sát thương LP không được âm.");
        var prev = CurrentLp;
        CurrentLp = Math.Max(MinLp, CurrentLp - amount);
        return prev - CurrentLp;
    }

    public int Heal(int amount)
    {
        if (amount < 0)
            throw new MatchRuleViolationException("Lượng hồi LP không được âm.");
        var prev = CurrentLp;
        CurrentLp = Math.Min(MaxLp, CurrentLp + amount);
        return CurrentLp - prev;
    }

    public void Restore(int exactLp)
    {
        CurrentLp = Math.Clamp(exactLp, MinLp, MaxLp);
    }
}
