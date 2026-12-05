using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Cards;

public sealed record RawSynthesisData(
    string Formula,
    Dictionary<string, int> ElementCounts,
    bool RequiresHeating,
    bool AllowDirectWithoutBalance = false);

public sealed record RawCardRecord(
    string CardCode,
    int SourceCardId,
    string DeckSection,
    string Category,
    string CategoryLabelVi,
    string Name,
    string Formula,
    int BaseAtk,
    int BaseDef,
    int StandardQuantity,
    bool IsInStandardDeck,
    string GraphicTier,
    string EffectText,
    string KnowledgeText,
    string Topic,
    string SafetyNote,
    string? LinkedQuestionCode,
    RawSynthesisData? Synthesis,
    string ArtworkPath,
    string? ChemicalClass = null,
    int MaxCopies = 0);

/// <summary>
/// GoF Factory Method (TV2): khởi tạo đa hình 6 lớp con CardDefinition từ dữ liệu JSON ngoài.
/// </summary>
public interface ICardFactory
{
    CardDefinition Create(RawCardRecord record);
}

public sealed class CardFactory : ICardFactory
{
    private readonly Dictionary<string, Func<RawCardRecord, DeckSection, CardGraphicTier, CardDefinition>> _creators;

    public CardFactory()
    {
        _creators = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Element"] = (r, ds, tier) => new ElementCard(
                r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                r.ChemicalClass ?? "", r.MaxCopies),

            ["Compound"] = (r, ds, tier) =>
            {
                if (r.Synthesis is null)
                    throw new InvalidCardDataException($"Thẻ hợp chất '{r.CardCode}' thiếu dữ liệu công thức tổng hợp.");
                var recipe = new SynthesisRecipe(
                    r.Synthesis.Formula,
                    r.Synthesis.ElementCounts,
                    r.Synthesis.RequiresHeating,
                    r.Synthesis.AllowDirectWithoutBalance);
                return new CompoundCard(
                    r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                    r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                    r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                    recipe, r.ChemicalClass ?? "", r.MaxCopies > 0 ? r.MaxCopies : 1);
            },

            ["Spell"] = (r, ds, tier) => new SpellCard(
                r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                r.ChemicalClass ?? "", r.MaxCopies),

            ["Trap"] = (r, ds, tier) => new TrapCard(
                r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                r.ChemicalClass ?? "", r.MaxCopies),

            ["Balance"] = (r, ds, tier) => new BalanceCard(
                r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                r.ChemicalClass ?? "", r.MaxCopies),

            ["Challenge"] = (r, ds, tier) => new ChallengeCard(
                r.CardCode, r.SourceCardId, ds, r.CategoryLabelVi, r.Name, r.Formula,
                r.BaseAtk, r.BaseDef, r.StandardQuantity, r.IsInStandardDeck, tier,
                r.EffectText, r.KnowledgeText, r.Topic, r.SafetyNote, r.ArtworkPath,
                r.LinkedQuestionCode, 20, 300, r.ChemicalClass ?? "", r.MaxCopies)
        };
    }

    public CardDefinition Create(RawCardRecord record)
    {
        if (record is null)
            throw new InvalidCardDataException("Dữ liệu thẻ bài rỗng.");

        var section = record.DeckSection.Equals("ExtraDeck", StringComparison.OrdinalIgnoreCase)
            ? DeckSection.ExtraDeck
            : DeckSection.MainDeck;

        var tier = record.GraphicTier switch
        {
            "I" or "Bronze" => CardGraphicTier.Bronze,
            "II" or "Silver" => CardGraphicTier.Silver,
            "III" or "Gold" => CardGraphicTier.Gold,
            _ => CardGraphicTier.Silver
        };

        if (!_creators.TryGetValue(record.Category, out var creator))
            throw new InvalidCardDataException($"Loại thẻ không được hỗ trợ: '{record.Category}' ({record.CardCode}).");

        return creator(record, section, tier);
    }
}
