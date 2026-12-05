using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Decks;

namespace ChemistryCardGame.Application.Services;

/// <summary>
/// Quản lý Bộ bài chuẩn 40 lá (32 Nguyên tố + 5 Phép + 3 Bẫy), Bộ bài tùy chỉnh của người chơi
/// và Hệ thống Mở khóa / Sưu tập Hợp chất (Mục 4 & Mục 6).
/// </summary>
public sealed class DeckAndCollectionService
{
    private readonly IGameDataCatalog _catalog;
    private readonly DeckValidator _validator;
    private readonly ICustomDeckRepository _customDecks;
    private readonly IUnlockCollectionRepository _unlocks;
    private readonly IPlayerRepository _players;
    private readonly IClockProvider _clock;

    public DeckAndCollectionService(
        IGameDataCatalog catalog,
        DeckValidator validator,
        ICustomDeckRepository customDecks,
        IUnlockCollectionRepository unlocks,
        IPlayerRepository players,
        IClockProvider clock)
    {
        _catalog = catalog;
        _validator = validator;
        _customDecks = customDecks;
        _unlocks = unlocks;
        _players = players;
        _clock = clock;
    }

    public DeckValidationResultDto ValidateDeckEntries(IReadOnlyList<CustomDeckEntryRequest> rawEntries)
    {
        var deckEntries = new List<DeckEntry>();
        var unknownErrors = new List<string>();

        foreach (var item in rawEntries ?? Array.Empty<CustomDeckEntryRequest>())
        {
            if (item.Quantity <= 0) continue;
            try
            {
                var card = _catalog.GetCardByCode(item.CardCode);
                deckEntries.Add(new DeckEntry(card, item.Quantity));
            }
            catch (InvalidCardDataException)
            {
                unknownErrors.Add($"Mã thẻ '{item.CardCode}' không tồn tại trong dữ liệu chính thức.");
            }
        }

        var result = _validator.EvaluateBattleDeck(deckEntries);
        if (unknownErrors.Count == 0)
            return result;

        var merged = unknownErrors.Concat(result.Errors).ToList();
        return result with { IsValid = false, Errors = merged };
    }

    public async Task<IReadOnlyList<CustomDeckDto>> ListPlayerDecksAsync(Guid playerId, CancellationToken ct = default)
    {
        var player = await _players.GetByIdAsync(playerId, ct);
        var activeId = player?.Profile.ActiveDeckId ?? "StandardDeckV2_2";

        var list = new List<CustomDeckDto>();

        // 1. Các bộ bài chuẩn cài sẵn (32 Nguyên tố + 5 Phép + 3 Bẫy)
        foreach (var preset in _catalog.GetPresetDecks())
        {
            var validation = _validator.EvaluateBattleDeck(preset.MainDeckEntries);
            list.Add(new CustomDeckDto(
                preset.DeckId,
                preset.Name,
                IsPreset: true,
                IsSelected: preset.DeckId.Equals(activeId, StringComparison.OrdinalIgnoreCase),
                preset.Description,
                preset.Playstyle,
                validation,
                preset.MainDeckEntries.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList(),
                DateTime.UnixEpoch));
        }

        // 2. Các bộ bài tùy chỉnh do người chơi tạo
        var customs = await _customDecks.ListByOwnerAsync(playerId, ct);
        foreach (var stored in customs)
        {
            var resolvedEntries = new List<DeckEntry>();
            foreach (var raw in stored.Entries)
            {
                try
                {
                    if (raw.Quantity > 0)
                        resolvedEntries.Add(new DeckEntry(_catalog.GetCardByCode(raw.CardCode), raw.Quantity));
                }
                catch (InvalidCardDataException) { /* bỏ qua mã thẻ lỗi */ }
            }

            var validation = _validator.EvaluateBattleDeck(resolvedEntries);
            list.Add(new CustomDeckDto(
                stored.DeckId,
                stored.Name,
                IsPreset: false,
                IsSelected: stored.DeckId.Equals(activeId, StringComparison.OrdinalIgnoreCase),
                Description: "Bộ bài tùy chỉnh của bạn",
                Playstyle: "Tùy chỉnh 40 lá",
                validation,
                resolvedEntries.Select(e => new DeckEntryDto(e.Card.CardCode, e.Card.SourceCardId, e.Card.Name, e.Card.Category, e.Quantity)).ToList(),
                stored.UpdatedAtUtc));
        }

        // Đảm bảo luôn có 1 bộ đang chọn
        if (!list.Any(d => d.IsSelected) && list.Count > 0)
            list[0] = list[0] with { IsSelected = true };

        return list;
    }

    public async Task<CustomDeckDto> CreateOrUpdateCustomDeckAsync(
        Guid playerId,
        string? deckId,
        SaveCustomDeckRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length < 2 || request.Name.Trim().Length > 60)
            throw new InvalidDeckException("Tên bộ bài phải dài từ 2 đến 60 ký tự.");

        if (!string.IsNullOrWhiteSpace(deckId) && _catalog.GetPresetDeckById(deckId) is not null)
            throw new InvalidDeckException("Không thể ghi đè trực tiếp bộ bài tiêu chuẩn mặc định — hãy lưu thành bộ bài tùy chỉnh mới.");

        var validation = ValidateDeckEntries(request.Entries);
        if (!validation.IsValid)
            throw new InvalidDeckException("Bộ bài chưa hợp lệ: " + string.Join(" | ", validation.Errors));

        var id = string.IsNullOrWhiteSpace(deckId) ? $"custom_{Guid.NewGuid():N}"[..20] : deckId.Trim();
        var cleanedEntries = request.Entries
            .Where(e => e.Quantity > 0)
            .GroupBy(e => e.CardCode.Trim().ToUpperInvariant())
            .Select(g => new CustomDeckEntryRequest(g.Key, g.Sum(x => x.Quantity)))
            .ToList();

        var stored = new StoredCustomDeck(id, playerId, request.Name.Trim(), cleanedEntries, _clock.UtcNow);
        await _customDecks.UpsertAsync(stored, ct);

        var resolvedEntries = cleanedEntries.Select(e =>
        {
            var card = _catalog.GetCardByCode(e.CardCode);
            return new DeckEntryDto(card.CardCode, card.SourceCardId, card.Name, card.Category, e.Quantity);
        }).ToList();

        var player = await _players.GetByIdAsync(playerId, ct);
        return new CustomDeckDto(
            stored.DeckId,
            stored.Name,
            IsPreset: false,
            IsSelected: player?.Profile.ActiveDeckId.Equals(stored.DeckId, StringComparison.OrdinalIgnoreCase) == true,
            Description: "Bộ bài tùy chỉnh của bạn",
            Playstyle: "Tùy chỉnh 40 lá",
            validation,
            resolvedEntries,
            stored.UpdatedAtUtc);
    }

    public async Task DeleteCustomDeckAsync(Guid playerId, string deckId, CancellationToken ct = default)
    {
        if (_catalog.GetPresetDeckById(deckId) is not null)
            throw new InvalidDeckException("Không thể xóa bộ bài tiêu chuẩn hệ thống.");

        await _customDecks.DeleteAsync(deckId, playerId, ct);

        var player = await _players.GetByIdAsync(playerId, ct);
        if (player is not null && player.Profile.ActiveDeckId.Equals(deckId, StringComparison.OrdinalIgnoreCase))
        {
            player.Profile.SetActiveDeck("StandardDeckV2_2");
            await _players.UpdateAsync(player, ct);
        }
    }

    public async Task<string> SelectActiveDeckAsync(Guid playerId, string deckId, CancellationToken ct = default)
    {
        var resolved = await ResolvePlayableDeckAsync(playerId, deckId, ct);
        var player = await _players.GetByIdAsync(playerId, ct)
            ?? throw new UnauthorizedMatchActionException("Không tìm thấy tài khoản người chơi.");
        player.Profile.SetActiveDeck(resolved.DeckId);
        await _players.UpdateAsync(player, ct);
        return resolved.DeckId;
    }

    public async Task<DeckDefinition> ResolvePlayableDeckAsync(Guid playerId, string? requestedDeckId, CancellationToken ct = default)
    {
        var deckId = requestedDeckId;
        if (string.IsNullOrWhiteSpace(deckId))
        {
            var player = await _players.GetByIdAsync(playerId, ct);
            deckId = player?.Profile.ActiveDeckId ?? "StandardDeckV2_2";
        }

        // Kiểm tra bộ chuẩn cài sẵn trước
        var preset = _catalog.GetPresetDeckById(deckId);
        if (preset is not null)
        {
            _validator.ValidateStandardDeck(preset);
            return preset;
        }

        // Kiểm tra bộ tùy chỉnh của người chơi
        var custom = await _customDecks.GetByIdAsync(deckId, playerId, ct);
        if (custom is null)
            return _catalog.GetStandardDeckV22();

        var mainEntries = custom.Entries
            .Where(e => e.Quantity > 0)
            .Select(e => new DeckEntry(_catalog.GetCardByCode(e.CardCode), e.Quantity))
            .ToList();
        var extraEntries = _catalog.GetStandardDeckV22().ExtraDeckEntries;
        var built = new DeckDefinition(custom.DeckId, custom.Name, false, mainEntries, extraEntries, "Bộ bài tùy chỉnh", "Tùy chỉnh 40 lá");
        _validator.ValidateStandardDeck(built);
        return built;
    }

    /// <summary>
    /// Hệ thống Khám phá & Mở khóa Hợp chất (Mục 6):
    /// Thẻ chưa mở khóa CHỈ trả về CardCode & SourceCardId — TUYỆT ĐỐI ẨN tên, công thức, ảnh, ATK, DEF, hiệu ứng, kiến thức!
    /// </summary>
    public async Task<CompoundCollectionDto> GetCompoundCollectionAsync(Guid playerId, CancellationToken ct = default)
    {
        var unlockedList = await _unlocks.GetUnlockedByPlayerAsync(playerId, ct);
        var unlockedMap = unlockedList.ToDictionary(u => u.CardCode, StringComparer.OrdinalIgnoreCase);

        var compounds = _catalog.GetAllCards()
            .Where(c => c.Category == CardCategory.Compound)
            .OrderBy(c => c.SourceCardId)
            .ToList();

        var items = new List<CompoundCollectionItemDto>(compounds.Count);
        foreach (var comp in compounds)
        {
            if (unlockedMap.TryGetValue(comp.CardCode, out var rec))
            {
                items.Add(new CompoundCollectionItemDto(
                    comp.CardCode,
                    comp.SourceCardId,
                    IsUnlocked: true,
                    rec.UnlockedAtUtc,
                    rec.SynthesisCount,
                    comp.ToDto()));
            }
            else
            {
                // Bảo mật thông tin thẻ chưa khám phá ngay từ Server (TC13)
                items.Add(new CompoundCollectionItemDto(
                    comp.CardCode,
                    comp.SourceCardId,
                    IsUnlocked: false,
                    UnlockedAtUtc: null,
                    SynthesisCount: 0,
                    Card: null));
            }
        }

        return new CompoundCollectionDto(
            UnlockedCount: unlockedMap.Count,
            TotalCompounds: compounds.Count,
            Items: items);
    }
}
