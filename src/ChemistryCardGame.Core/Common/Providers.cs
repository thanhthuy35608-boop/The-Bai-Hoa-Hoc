using System.Security.Cryptography;

namespace ChemistryCardGame.Core.Common;

public interface IRandomProvider
{
    int NextInt(int minInclusive, int maxExclusive);
}

public interface IClockProvider
{
    DateTime UtcNow { get; }
}

public sealed class SecureRandomProvider : IRandomProvider
{
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
        return RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
    }
}

public sealed class SeededRandomProvider : IRandomProvider
{
    private readonly Random _random;

    public SeededRandomProvider(int seed)
    {
        _random = new Random(seed);
    }

    public int NextInt(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
}

public sealed class SystemClockProvider : IClockProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}

public sealed class ManualClockProvider : IClockProvider
{
    public DateTime UtcNow { get; private set; }

    public ManualClockProvider(DateTime initialUtc)
    {
        UtcNow = DateTime.SpecifyKind(initialUtc, DateTimeKind.Utc);
    }

    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    public void SetUtc(DateTime utc) => UtcNow = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
}
