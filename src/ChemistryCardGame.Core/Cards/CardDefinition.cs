using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Cards;

/// <summary>
/// Lớp trừu tượng gốc cho toàn bộ 6 phân loại thẻ bài hóa học (Inheritance + Cross-Module LSP).
/// </summary>
public abstract class CardDefinition
{
    public string CardCode { get; }
    public int SourceCardId { get; }
    public DeckSection DeckSection { get; }
    public abstract CardCategory Category { get; }
    public string CategoryLabelVi { get; }
    public string ChemicalClass { get; }
    public string Name { get; }
    public string Formula { get; }
    public int BaseAtk { get; }
    public int BaseDef { get; }
    public int StandardQuantity { get; }
    public int MaxCopies { get; }
    public bool IsInStandardDeck { get; }
    public CardGraphicTier GraphicTier { get; }
    public string EffectText { get; }
    public string KnowledgeText { get; }
    public string Topic { get; }
    public string SafetyNote { get; }
    public string ArtworkPath { get; }

    protected CardDefinition(
        string cardCode,
        int sourceCardId,
        DeckSection deckSection,
        string categoryLabelVi,
        string name,
        string formula,
        int baseAtk,
        int baseDef,
        int standardQuantity,
        bool isInStandardDeck,
        CardGraphicTier graphicTier,
        string effectText,
        string knowledgeText,
        string topic,
        string safetyNote,
        string artworkPath,
        string chemicalClass = "",
        int maxCopies = 0)
    {
        if (string.IsNullOrWhiteSpace(cardCode))
            throw new InvalidCardDataException("CardCode không được rỗng.");
        if (sourceCardId <= 0)
            throw new InvalidCardDataException($"SourceCardId không hợp lệ cho thẻ '{cardCode}'.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidCardDataException($"Tên thẻ không được rỗng ({cardCode}).");
        if (baseAtk < 0 || baseDef < 0)
            throw new InvalidCardDataException($"Chỉ số ATK/DEF không được âm ({cardCode}).");
        if (standardQuantity < 0)
            throw new InvalidCardDataException($"Số lượng chuẩn không được âm ({cardCode}).");

        CardCode = cardCode.Trim();
        SourceCardId = sourceCardId;
        DeckSection = deckSection;
        CategoryLabelVi = categoryLabelVi.Trim();
        ChemicalClass = string.IsNullOrWhiteSpace(chemicalClass) ? CategoryLabelVi : chemicalClass.Trim();
        Name = name.Trim();
        Formula = formula.Trim();
        BaseAtk = baseAtk;
        BaseDef = baseDef;
        StandardQuantity = standardQuantity;
        MaxCopies = maxCopies > 0 ? maxCopies : (standardQuantity > 0 ? standardQuantity : 1);
        IsInStandardDeck = isInStandardDeck;
        GraphicTier = graphicTier;
        EffectText = effectText.Trim();
        KnowledgeText = knowledgeText.Trim();
        Topic = topic.Trim();
        SafetyNote = safetyNote.Trim();
        ArtworkPath = artworkPath.Trim();
    }

    public virtual bool CanOccupyMonsterSlot() => false;
    public virtual bool CanOccupySpellTrapSlot() => false;
    public virtual bool CanNormalPlayFromHand() => false;
    public virtual bool CanParticipateInCombat() => false;
    public virtual bool CanBeSynthesisMaterial() => false;
    public virtual bool IsBalanceWildcard() => false;
    public virtual bool OpensChallengeModal() => false;
    public virtual CardZone GetDefaultPlayedZone() => CardZone.Graveyard;

    public virtual CardDefinitionDto ToDto() => new(
        CardCode,
        SourceCardId,
        DeckSection,
        Category,
        CategoryLabelVi,
        Name,
        Formula,
        BaseAtk,
        BaseDef,
        StandardQuantity,
        IsInStandardDeck,
        GraphicTier,
        EffectText,
        KnowledgeText,
        Topic,
        SafetyNote,
        LinkedQuestionCode: null,
        Synthesis: null,
        ArtworkPath,
        ChemicalClass,
        MaxCopies);
}
