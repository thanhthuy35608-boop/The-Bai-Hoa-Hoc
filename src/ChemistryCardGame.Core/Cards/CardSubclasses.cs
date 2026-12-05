using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Cards;

public sealed class SynthesisRecipe
{
    public string Formula { get; }
    public IReadOnlyDictionary<string, int> ElementCounts { get; }
    public IReadOnlyList<string> RequiredElements { get; }
    public bool IsComplex { get; }
    public bool RequiresBalanceCard { get; }
    public bool RequiresHeating { get; }
    public bool AllowDirectWithoutBalance { get; }

    public SynthesisRecipe(
        string formula,
        IReadOnlyDictionary<string, int> elementCounts,
        bool requiresHeating,
        bool allowDirectWithoutBalance = false)
    {
        if (string.IsNullOrWhiteSpace(formula))
            throw new InvalidCardDataException("Công thức tổng hợp không được rỗng.");
        if (elementCounts is null || elementCounts.Count == 0)
            throw new InvalidCardDataException($"Công thức '{formula}' phải có ít nhất 1 nguyên tố.");

        Formula = formula.Trim();
        ElementCounts = new Dictionary<string, int>(elementCounts, StringComparer.OrdinalIgnoreCase);
        RequiredElements = ElementCounts.Keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

        // Quy ước chính thức từ dữ liệu Excel:
        // Đơn giản: <= 2 nguyên tố và chỉ số <= 2, HOẶC được dữ liệu chính thức đánh dấu tổng hợp trực tiếp (vd: Fe2O3).
        // Phức tạp: >= 3 nguyên tố khác nhau HOẶC có chỉ số >= 3 (trừ ngoại lệ tổng hợp trực tiếp trong dữ liệu chính thức).
        var maxSubscript = ElementCounts.Values.Max();
        var formulaComplex = RequiredElements.Count >= 3 || maxSubscript >= 3;
        AllowDirectWithoutBalance = allowDirectWithoutBalance;
        IsComplex = allowDirectWithoutBalance ? false : formulaComplex;
        RequiresBalanceCard = IsComplex;
        RequiresHeating = requiresHeating;
    }

    public SynthesisFormulaDto ToDto() => new(
        Formula,
        ElementCounts,
        RequiredElements,
        IsComplex,
        RequiresBalanceCard,
        RequiresHeating,
        AllowDirectWithoutBalance);
}

public sealed class ElementCard : CardDefinition
{
    private static readonly HashSet<string> MetalsBeforeH = new(StringComparer.OrdinalIgnoreCase)
        { "K", "Na", "Ba", "Ca", "Mg", "Al", "Mn", "Zn", "Cr", "Fe", "Pb" };
    private static readonly HashSet<string> DiluteAcidTargets = new(StringComparer.OrdinalIgnoreCase)
        { "Mg", "Al", "Zn", "Fe" };
    private static readonly HashSet<string> NobleMetals = new(StringComparer.OrdinalIgnoreCase)
        { "Cu", "Hg", "Ag", "Au" };

    public override CardCategory Category => CardCategory.Element;
    public string ElementSymbol => Formula;
    public bool IsMetalBeforeHydrogen => MetalsBeforeH.Contains(Formula);
    public bool IsValidDiluteAcidTarget => DiluteAcidTargets.Contains(Formula);
    public bool IsNobleMetalAfterHydrogen => NobleMetals.Contains(Formula);

    public ElementCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        string chemicalClass = "", int maxCopies = 0)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    { }

    public override bool CanOccupyMonsterSlot() => true;
    public override bool CanNormalPlayFromHand() => true;
    public override bool CanParticipateInCombat() => true;
    public override bool CanBeSynthesisMaterial() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.FieldMonster;
}

public sealed class CompoundCard : CardDefinition
{
    public override CardCategory Category => CardCategory.Compound;
    public SynthesisRecipe Recipe { get; }

    public CompoundCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        SynthesisRecipe recipe, string chemicalClass = "", int maxCopies = 1)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    {
        Recipe = recipe ?? throw new InvalidCardDataException($"Hợp chất '{cardCode}' thiếu công thức tổng hợp.");
    }

    public override bool CanOccupyMonsterSlot() => true;
    public override bool CanParticipateInCombat() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.FieldMonster;

    public override CardDefinitionDto ToDto() => base.ToDto() with { Synthesis = Recipe.ToDto() };
}

public sealed class SpellCard : CardDefinition
{
    public override CardCategory Category => CardCategory.Spell;

    public SpellCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        string chemicalClass = "", int maxCopies = 0)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    { }

    public override bool CanOccupySpellTrapSlot() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.Graveyard;
}

public sealed class TrapCard : CardDefinition
{
    public override CardCategory Category => CardCategory.Trap;

    public TrapCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        string chemicalClass = "", int maxCopies = 0)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    { }

    public override bool CanOccupySpellTrapSlot() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.FieldSpellTrap;
}

public sealed class BalanceCard : CardDefinition
{
    public override CardCategory Category => CardCategory.Balance;
    public bool AllowsUnlimitedAtomCompensation => true;

    public BalanceCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        string chemicalClass = "", int maxCopies = 0)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    { }

    public override bool IsBalanceWildcard() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.Graveyard;
}

public sealed class ChallengeCard : CardDefinition
{
    public override CardCategory Category => CardCategory.Challenge;
    public string? LinkedQuestionCode { get; }
    public int TimeLimitSeconds { get; }
    public int RewardLp { get; }

    public ChallengeCard(
        string cardCode, int sourceCardId, DeckSection deckSection, string categoryLabelVi,
        string name, string formula, int baseAtk, int baseDef, int standardQuantity,
        bool isInStandardDeck, CardGraphicTier graphicTier, string effectText,
        string knowledgeText, string topic, string safetyNote, string artworkPath,
        string? linkedQuestionCode = null, int timeLimitSeconds = 20, int rewardLp = 300,
        string chemicalClass = "", int maxCopies = 0)
        : base(cardCode, sourceCardId, deckSection, categoryLabelVi, name, formula, baseAtk, baseDef,
            standardQuantity, isInStandardDeck, graphicTier, effectText, knowledgeText, topic, safetyNote, artworkPath,
            chemicalClass, maxCopies)
    {
        LinkedQuestionCode = string.IsNullOrWhiteSpace(linkedQuestionCode) ? null : linkedQuestionCode.Trim();
        TimeLimitSeconds = timeLimitSeconds;
        RewardLp = rewardLp;
    }

    public override bool OpensChallengeModal() => true;
    public override CardZone GetDefaultPlayedZone() => CardZone.ChallengePending;

    public override CardDefinitionDto ToDto() => base.ToDto() with { LinkedQuestionCode = LinkedQuestionCode };
}
