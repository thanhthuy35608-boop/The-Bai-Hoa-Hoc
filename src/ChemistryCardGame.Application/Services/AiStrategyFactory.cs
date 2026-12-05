using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Ai;

namespace ChemistryCardGame.Application.Services;

public sealed class AiStrategyFactory : IAiStrategyFactory
{
    private readonly Dictionary<string, IAiStrategy> _strategies = new(StringComparer.OrdinalIgnoreCase);

    public AiStrategyFactory(IEnumerable<IAiStrategy>? customStrategies = null)
    {
        Register("Easy", new EasyAiStrategy());
        Register("Hard", new HardAiStrategy());

        if (customStrategies is not null)
        {
            foreach (var s in customStrategies)
                Register(s.StrategyKey, s);
        }
    }

    public void Register(string key, IAiStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        _strategies[key] = strategy;
    }

    public IAiStrategy Resolve(MatchMode mode) => mode switch
    {
        MatchMode.PracticeAiHard => _strategies["Hard"],
        _ => _strategies["Easy"]
    };

    public IReadOnlyList<string> GetRegisteredKeys() => _strategies.Keys.ToList();
}
