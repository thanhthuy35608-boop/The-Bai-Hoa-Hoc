using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;

namespace ChemistryCardGame.Infrastructure.Catalog;

public sealed class JsonGameDataCatalog : IGameDataCatalog
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly Dictionary<string, CardDefinition> _cardsByCode;
    private readonly List<CardDefinition> _allCards;
    private readonly Dictionary<string, QuestionDefinition> _questionsByCode;
    private readonly List<QuestionDefinition> _allQuestions;
    private readonly DeckDefinition _standardDeck;
    private readonly List<DeckDefinition> _presetDeckDefs;

    public GameRulesConfig Rules { get; }
    public BalanceConfig Balance { get; }
    public StandardDeckDto StandardDeckDto { get; }
    public IReadOnlyList<DeckPresetDto> PresetDecks { get; }
    public IReadOnlyList<KnowledgeTopicDto> KnowledgeTopics { get; }
    public int TotalCompoundCount { get; }

    public JsonGameDataCatalog(string? configuredDataDirectory, ICardFactory cardFactory, DeckValidator deckValidator)
    {
        var dataDir = ResolveDataDirectory(configuredDataDirectory);

        Rules = LoadValidatedFile<GameRulesConfig>(Path.Combine(dataDir, "rules_v2_2.json"), r => r.SchemaVersion);
        Balance = LoadValidatedFile<BalanceConfig>(Path.Combine(dataDir, "balance_config.json"), b => b.SchemaVersion);

        var qEnvelope = LoadValidatedFile<QuestionsFileEnvelope>(Path.Combine(dataDir, "questions_v2_2.json"), e => e.SchemaVersion);
        _allQuestions = qEnvelope.Questions.Select(q => new QuestionDefinition(
            q.QuestionCode, q.SourceIndex, q.CardTitle, q.Prompt, q.Options,
            q.CorrectOption, q.Explanation, q.TimeLimitSeconds, q.RewardLp,
            q.IsStandardMatchQuestion, q.LinkedCardCode)).ToList();
        _questionsByCode = _allQuestions.ToDictionary(q => q.QuestionCode, StringComparer.OrdinalIgnoreCase);

        var cEnvelope = LoadValidatedFile<CardsFileEnvelope>(Path.Combine(dataDir, "cards.json"), e => e.SchemaVersion);
        _allCards = cEnvelope.Cards.Select(cardFactory.Create).ToList();
        _cardsByCode = _allCards.ToDictionary(c => c.CardCode, StringComparer.OrdinalIgnoreCase);
        TotalCompoundCount = _allCards.Count(c => c.Category == CardCategory.Compound);

        var dEnvelope = LoadValidatedFile<StandardDeckFileEnvelope>(Path.Combine(dataDir, "standard_deck_v2_2.json"), e => e.SchemaVersion);
        var extraEntries = dEnvelope.ExtraDeckEntries.Select(e => new DeckEntry(GetCardByCode(e.CardCode), e.Quantity)).ToList();

        _presetDeckDefs = new List<DeckDefinition>();
        var presetDtos = new List<DeckPresetDto>();

        if (dEnvelope.PresetDecks is { Count: > 0 })
        {
            foreach (var rawPreset in dEnvelope.PresetDecks)
            {
                var pMain = rawPreset.MainDeckEntries.Select(e => new DeckEntry(GetCardByCode(e.CardCode), e.Quantity)).ToList();
                var pDef = new DeckDefinition(rawPreset.DeckId, rawPreset.Name, true, pMain, extraEntries, rawPreset.Description, rawPreset.Playstyle);
                deckValidator.ValidateStandardDeck(pDef);
                _presetDeckDefs.Add(pDef);
                presetDtos.Add(new DeckPresetDto(
                    pDef.DeckId,
                    pDef.Name,
                    pDef.Description,
                    pDef.Playstyle,
                    pDef.TotalMainCards,
                    rawPreset.MainDeckBreakdown,
                    pMain.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList()));
            }
            _standardDeck = _presetDeckDefs[0];
        }
        else
        {
            var mainEntries = dEnvelope.MainDeckEntries.Select(e => new DeckEntry(GetCardByCode(e.CardCode), e.Quantity)).ToList();
            _standardDeck = new DeckDefinition(dEnvelope.DeckId, dEnvelope.Name, dEnvelope.IsLockedStandard, mainEntries, extraEntries, dEnvelope.Description ?? "", dEnvelope.Playstyle ?? "");
            deckValidator.ValidateStandardDeck(_standardDeck);
            _presetDeckDefs.Add(_standardDeck);
            presetDtos.Add(new DeckPresetDto(
                _standardDeck.DeckId,
                _standardDeck.Name,
                _standardDeck.Description,
                _standardDeck.Playstyle,
                _standardDeck.TotalMainCards,
                dEnvelope.MainDeckBreakdown,
                mainEntries.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList()));
        }

        PresetDecks = presetDtos;
        StandardDeckDto = new StandardDeckDto(
            _standardDeck.DeckId,
            _standardDeck.Name,
            _standardDeck.IsLockedStandard,
            _standardDeck.TotalMainCards,
            _standardDeck.TotalExtraCards,
            dEnvelope.MainDeckBreakdown,
            _standardDeck.MainDeckEntries.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList(),
            extraEntries.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList(),
            PresetDecks);

        var kEnvelope = LoadValidatedFile<KnowledgeFileEnvelope>(Path.Combine(dataDir, "knowledge_reference.json"), e => e.SchemaVersion);
        KnowledgeTopics = kEnvelope.Topics;
    }

    public DeckDefinition GetStandardDeckV22() => _standardDeck;
    public IReadOnlyList<DeckDefinition> GetPresetDecks() => _presetDeckDefs;
    public DeckDefinition? GetPresetDeckById(string deckId) =>
        _presetDeckDefs.FirstOrDefault(d => d.DeckId.Equals(deckId, StringComparison.OrdinalIgnoreCase));

    public CardDefinition GetCardByCode(string cardCode)
    {
        if (!_cardsByCode.TryGetValue(cardCode, out var card))
            throw new InvalidCardDataException($"Không tìm thấy mã thẻ '{cardCode}' trong dữ liệu catalog.");
        return card;
    }

    public IReadOnlyList<CardDefinition> GetAllCards() => _allCards;

    public QuestionDefinition GetQuestionByCode(string questionCode)
    {
        if (!_questionsByCode.TryGetValue(questionCode, out var q))
            throw new InvalidCardDataException($"Không tìm thấy mã câu hỏi '{questionCode}' trong ngân hàng câu hỏi.");
        return q;
    }

    public IReadOnlyList<QuestionDefinition> GetAllQuestions() => _allQuestions;

    public static string ResolveDataDirectory(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath))
        {
            var resolved = Path.IsPathRooted(configuredPath)
                ? configuredPath
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configuredPath));
            if (Directory.Exists(resolved) && File.Exists(Path.Combine(resolved, "cards.json")))
                return resolved;

            var fromCwd = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), configuredPath));
            if (Directory.Exists(fromCwd) && File.Exists(Path.Combine(fromCwd, "cards.json")))
                return fromCwd;
        }

        foreach (var startDir in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var cur = new DirectoryInfo(startDir);
            while (cur is not null)
            {
                var candidate = Path.Combine(cur.FullName, "data");
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "cards.json")))
                    return candidate;
                cur = cur.Parent;
            }
        }

        throw new InvalidCardDataException("Không tìm thấy thư mục dữ liệu 'data/cards.json'. Kiểm tra cấu hình GameData:DataDirectory.");
    }

    private static T LoadValidatedFile<T>(string filePath, Func<T, string?> versionAccessor)
    {
        if (!File.Exists(filePath))
            throw new InvalidCardDataException($"Thiếu tệp dữ liệu bắt buộc: '{Path.GetFileName(filePath)}'.");

        try
        {
            var raw = File.ReadAllText(filePath);
            var parsed = JsonSerializer.Deserialize<T>(raw, JsonOpts)
                ?? throw new InvalidCardDataException($"Tệp dữ liệu '{Path.GetFileName(filePath)}' rỗng hoặc không hợp lệ.");

            var schemaVer = versionAccessor(parsed);
            if (!string.Equals(schemaVer, "2.2.0", StringComparison.Ordinal))
                throw new InvalidCardDataException($"Phiên bản schema không khớp tại '{Path.GetFileName(filePath)}': '{schemaVer}' (cần '2.2.0').");

            return parsed;
        }
        catch (JsonException ex)
        {
            throw new InvalidCardDataException($"Lỗi cú pháp JSON trong '{Path.GetFileName(filePath)}': {ex.Message}", ex);
        }
    }

    private sealed class CardsFileEnvelope
    {
        public string SchemaVersion { get; set; } = string.Empty;
        public List<RawCardRecord> Cards { get; set; } = new();
    }

    private sealed class QuestionsFileEnvelope
    {
        public string SchemaVersion { get; set; } = string.Empty;
        public List<RawQuestionRecord> Questions { get; set; } = new();
    }

    private sealed class RawQuestionRecord
    {
        public string QuestionCode { get; set; } = string.Empty;
        public int SourceIndex { get; set; }
        public string CardTitle { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public Dictionary<string, string> Options { get; set; } = new();
        public string CorrectOption { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
        public int TimeLimitSeconds { get; set; } = 20;
        public int RewardLp { get; set; } = 300;
        public bool IsStandardMatchQuestion { get; set; }
        public string? LinkedCardCode { get; set; }
    }

    private sealed class RawPresetDeck
    {
        public string DeckId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Playstyle { get; set; } = string.Empty;
        public Dictionary<string, int> MainDeckBreakdown { get; set; } = new();
        public List<RawDeckEntry> MainDeckEntries { get; set; } = new();
    }

    private sealed class StandardDeckFileEnvelope
    {
        public string SchemaVersion { get; set; } = string.Empty;
        public string DeckId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Playstyle { get; set; }
        public bool IsLockedStandard { get; set; }
        public int MainDeckSize { get; set; }
        public int ExtraDeckSize { get; set; }
        public Dictionary<string, int> MainDeckBreakdown { get; set; } = new();
        public List<RawDeckEntry> MainDeckEntries { get; set; } = new();
        public List<RawDeckEntry> ExtraDeckEntries { get; set; } = new();
        public List<RawPresetDeck>? PresetDecks { get; set; }
    }

    private sealed class RawDeckEntry
    {
        public string CardCode { get; set; } = string.Empty;
        public int Quantity { get; set; }
    }

    private sealed class KnowledgeFileEnvelope
    {
        public string SchemaVersion { get; set; } = string.Empty;
        public List<KnowledgeTopicDto> Topics { get; set; } = new();
    }
}
