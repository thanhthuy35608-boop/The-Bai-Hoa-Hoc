using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Decks;

public sealed record DeckEntry(CardDefinition Card, int Quantity);

/// <summary>
/// Định nghĩa bộ bài (Aggregation tới CardDefinition).
/// </summary>
public sealed class DeckDefinition
{
    public string DeckId { get; }
    public string Name { get; }
    public string Description { get; }
    public string Playstyle { get; }
    public bool IsLockedStandard { get; }
    public IReadOnlyList<DeckEntry> MainDeckEntries { get; }
    public IReadOnlyList<DeckEntry> ExtraDeckEntries { get; }

    public int TotalMainCards => MainDeckEntries.Sum(e => e.Quantity);
    public int TotalExtraCards => ExtraDeckEntries.Sum(e => e.Quantity);

    public DeckDefinition(
        string deckId,
        string name,
        bool isLockedStandard,
        IEnumerable<DeckEntry> mainEntries,
        IEnumerable<DeckEntry> extraEntries,
        string description = "",
        string playstyle = "")
    {
        if (string.IsNullOrWhiteSpace(deckId))
            throw new InvalidDeckException("DeckId không được rỗng.");

        DeckId = deckId.Trim();
        Name = name.Trim();
        Description = description.Trim();
        Playstyle = playstyle.Trim();
        IsLockedStandard = isLockedStandard;
        MainDeckEntries = mainEntries.ToList();
        ExtraDeckEntries = extraEntries.ToList();
    }

    public List<CardInstance> MaterializeMainDeck(Guid ownerPlayerId)
    {
        var list = new List<CardInstance>(TotalMainCards);
        foreach (var entry in MainDeckEntries)
        {
            for (var i = 0; i < entry.Quantity; i++)
                list.Add(new CardInstance(Guid.NewGuid(), ownerPlayerId, entry.Card, CardZone.MainDeck));
        }
        return list;
    }

    public List<CardInstance> MaterializeExtraDeck(Guid ownerPlayerId)
    {
        var list = new List<CardInstance>(TotalExtraCards);
        foreach (var entry in ExtraDeckEntries)
        {
            for (var i = 0; i < entry.Quantity; i++)
                list.Add(new CardInstance(Guid.NewGuid(), ownerPlayerId, entry.Card, CardZone.ExtraDeck));
        }
        return list;
    }
}

public interface IDeckProvider
{
    DeckDefinition GetStandardDeckV22();
    IReadOnlyList<DeckDefinition> GetPresetDecks() => [GetStandardDeckV22()];
    DeckDefinition? GetPresetDeckById(string deckId) =>
        GetPresetDecks().FirstOrDefault(d => d.DeckId.Equals(deckId, StringComparison.OrdinalIgnoreCase));
    CardDefinition GetCardByCode(string cardCode);
    IReadOnlyList<CardDefinition> GetAllCards();
    QuestionDefinition GetQuestionByCode(string questionCode);
    IReadOnlyList<QuestionDefinition> GetAllQuestions();
}

/// <summary>
/// Kiểm định Bộ bài thi đấu chuẩn 40 lá (Mục 4.1 & 4.2):
/// Đúng 40 lá = 32 Nguyên tố + 5 Bài phép (gồm Phép thường & Bài phép – Cân Bằng CB-∞) + 3 Bài bẫy.
/// Không cho phép đưa Hợp chất hay Thử Thách vào Main Deck 40 lá, và kiểm tra chặt giới hạn số bản sao theo dữ liệu chính thức.
/// </summary>
public sealed class DeckValidator
{
    public const int RequiredMainCount = 40;
    public const int RequiredElements = 32;
    public const int RequiredSpells = 5;
    public const int RequiredTraps = 3;

    public DeckValidationResultDto EvaluateBattleDeck(IEnumerable<DeckEntry> mainEntries)
    {
        var errors = new List<string>();
        var list = mainEntries?.ToList() ?? new List<DeckEntry>();

        var grouped = list
            .GroupBy(e => e.Card.CardCode, StringComparer.OrdinalIgnoreCase)
            .Select(g => new DeckEntry(g.First().Card, g.Sum(x => x.Quantity)))
            .ToList();

        var elementCount = 0;
        var spellCount = 0;
        var trapCount = 0;
        var invalidCategoryCount = 0;

        foreach (var entry in grouped)
        {
            var card = entry.Card;
            if (entry.Quantity <= 0)
            {
                errors.Add($"Số lượng lá '{card.Name}' phải lớn hơn 0.");
                continue;
            }

            if (card.Category == CardCategory.Compound || card.DeckSection == DeckSection.ExtraDeck)
            {
                invalidCategoryCount += entry.Quantity;
                errors.Add($"Không được đưa lá Hợp chất '{card.Name} ({card.Formula})' vào bộ bài thi đấu 40 lá ban đầu.");
                continue;
            }

            if (card.Category == CardCategory.Challenge)
            {
                invalidCategoryCount += entry.Quantity;
                errors.Add($"Lá '{card.Name}' đã được cung cấp cố định riêng (5 lần/trận), không đưa vào bộ bài 40 lá.");
                continue;
            }

            if (entry.Quantity > card.MaxCopies)
            {
                errors.Add($"Lá '{card.Name} ({card.Formula})' vượt quá giới hạn bản sao: tối đa {card.MaxCopies} lá (đang chọn {entry.Quantity}).");
            }

            switch (card.Category)
            {
                case CardCategory.Element:
                    elementCount += entry.Quantity;
                    break;
                case CardCategory.Spell:
                case CardCategory.Balance:
                    spellCount += entry.Quantity;
                    break;
                case CardCategory.Trap:
                    trapCount += entry.Quantity;
                    break;
                default:
                    invalidCategoryCount += entry.Quantity;
                    errors.Add($"Loại thẻ không hợp lệ trong bộ bài thi đấu: '{card.Name}'.");
                    break;
            }
        }

        var total = elementCount + spellCount + trapCount + invalidCategoryCount;

        if (total < RequiredMainCount)
            errors.Add($"Bộ bài chưa đủ {RequiredMainCount} lá (hiện có {total}/{RequiredMainCount}, cần thêm {RequiredMainCount - total} lá).");
        else if (total > RequiredMainCount)
            errors.Add($"Bộ bài vượt quá {RequiredMainCount} lá (hiện có {total}/{RequiredMainCount}, cần bỏ bớt {total - RequiredMainCount} lá).");

        if (elementCount < RequiredElements)
            errors.Add($"Thiếu lá Nguyên tố: hiện có {elementCount}/{RequiredElements} lá (cần thêm {RequiredElements - elementCount} lá Nguyên tố).");
        else if (elementCount > RequiredElements)
            errors.Add($"Thừa lá Nguyên tố: hiện có {elementCount}/{RequiredElements} lá (cần bỏ bớt {elementCount - RequiredElements} lá Nguyên tố).");

        if (spellCount < RequiredSpells)
            errors.Add($"Thiếu lá Bài phép (gồm Phép & Cân Bằng CB-∞): hiện có {spellCount}/{RequiredSpells} lá (cần thêm {RequiredSpells - spellCount} lá).");
        else if (spellCount > RequiredSpells)
            errors.Add($"Thừa lá Bài phép (gồm Phép & Cân Bằng CB-∞): hiện có {spellCount}/{RequiredSpells} lá (cần bỏ bớt {spellCount - RequiredSpells} lá).");

        if (trapCount < RequiredTraps)
            errors.Add($"Thiếu lá Bài bẫy: hiện có {trapCount}/{RequiredTraps} lá (cần thêm {RequiredTraps - trapCount} lá Bài bẫy).");
        else if (trapCount > RequiredTraps)
            errors.Add($"Thừa lá Bài bẫy: hiện có {trapCount}/{RequiredTraps} lá (cần bỏ bớt {trapCount - RequiredTraps} lá Bài bẫy).");

        return new DeckValidationResultDto(
            IsValid: errors.Count == 0,
            TotalCards: total,
            ElementCount: elementCount,
            SpellCount: spellCount,
            TrapCount: trapCount,
            InvalidCategoryCount: invalidCategoryCount,
            Errors: errors);
    }

    public void ValidateStandardDeck(DeckDefinition deck)
    {
        if (deck is null)
            throw new InvalidDeckException("Bộ bài thi đấu không được null.");

        var result = EvaluateBattleDeck(deck.MainDeckEntries);
        if (!result.IsValid)
            throw new InvalidDeckException(string.Join(" ", result.Errors));

        if (deck.ExtraDeckEntries.Count == 0)
            throw new InvalidDeckException("Danh mục hợp chất tổng hợp (Extra Deck) không được rỗng.");

        if (deck.ExtraDeckEntries.Any(e => e.Quantity <= 0))
            throw new InvalidDeckException("Số lượng bản sao của mỗi lá hợp chất phải lớn hơn 0.");

        if (deck.ExtraDeckEntries.Any(e => e.Card.Category != CardCategory.Compound))
            throw new InvalidDeckException("Danh mục tổng hợp chỉ được chứa các lá Hợp chất.");
    }
}

/// <summary>
/// Thuật toán cốt lõi #3 (TV2): Fisher–Yates Shuffle O(N) tại server với IRandomProvider tiêm qua DI.
/// </summary>
public sealed class DeckShuffler
{
    public List<CardInstance> Shuffle(IReadOnlyList<CardInstance> sourceCards, IRandomProvider randomProvider)
    {
        ArgumentNullException.ThrowIfNull(sourceCards);
        ArgumentNullException.ThrowIfNull(randomProvider);

        var result = new List<CardInstance>(sourceCards);
        for (var i = result.Count - 1; i > 0; i--)
        {
            var j = randomProvider.NextInt(0, i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        if (result.Count != sourceCards.Count)
            throw new InvalidDeckException("Lỗi bảo toàn số lượng thẻ sau khi xáo Fisher–Yates.");

        return result;
    }
}
