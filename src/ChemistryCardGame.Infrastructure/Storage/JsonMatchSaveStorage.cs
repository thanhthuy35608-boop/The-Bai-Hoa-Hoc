using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Gameplay;
using ChemistryCardGame.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Storage;

/// <summary>
/// Lưu / Tải JSON trạng thái ván đấu (TV2 — thực thi ISaveStorage, hỗ trợ kiểm tra Schema & chống tệp hỏng).
/// </summary>
public sealed class JsonMatchSaveStorage : ISaveStorage
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _savesDirectory;
    private readonly IDbContextFactory<GameDbContext> _dbFactory;

    public string SavesDirectory => _savesDirectory;

    public JsonMatchSaveStorage(string savesDirectory, IDbContextFactory<GameDbContext> dbFactory)
    {
        _savesDirectory = Path.IsPathRooted(savesDirectory)
            ? savesDirectory
            : Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), savesDirectory));
        Directory.CreateDirectory(_savesDirectory);
        _dbFactory = dbFactory;
    }

    public async Task<SavedMatchSummaryDto> SaveAsync(MatchSaveStateDto saveState, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(saveState);
        Directory.CreateDirectory(_savesDirectory);

        var fileName = $"save_{saveState.SaveId:N}.json";
        var fullPath = Path.Combine(_savesDirectory, fileName);
        var json = JsonSerializer.Serialize(saveState, JsonOpts);
        await File.WriteAllTextAsync(fullPath, json, ct);

        var viewerLp = saveState.Player1.PlayerId == saveState.OwnerPlayerId ? saveState.Player1.LifePoints : saveState.Player2.LifePoints;
        var oppLp = saveState.Player1.PlayerId == saveState.OwnerPlayerId ? saveState.Player2.LifePoints : saveState.Player1.LifePoints;

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.SavedMatches.Add(new SavedMatchIndexEntity
        {
            SaveId = saveState.SaveId,
            OwnerPlayerId = saveState.OwnerPlayerId,
            SaveName = saveState.SaveName,
            SchemaVersion = saveState.SchemaVersion,
            Mode = saveState.Mode,
            TurnNumber = saveState.TurnNumber,
            ViewerLp = viewerLp,
            OpponentLp = oppLp,
            FileName = fileName,
            SavedAtUtc = saveState.SavedAtUtc
        });
        await db.SaveChangesAsync(ct);

        return new SavedMatchSummaryDto(
            saveState.SaveId, saveState.SaveName, saveState.SchemaVersion,
            saveState.Mode, saveState.TurnNumber, viewerLp, oppLp, saveState.SavedAtUtc);
    }

    public async Task<MatchSaveStateDto> LoadAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var meta = await db.SavedMatches.AsNoTracking().FirstOrDefaultAsync(s => s.SaveId == saveId, ct)
            ?? throw new SaveCorruptedException($"Không tìm thấy bản lưu với mã '{saveId}'.");

        if (meta.OwnerPlayerId != ownerPlayerId)
            throw new UnauthorizedMatchActionException("Bạn không có quyền nạp bản lưu của người chơi khác.");

        var fullPath = Path.Combine(_savesDirectory, meta.FileName);
        return await LoadFromFilePathAsync(fullPath, ct);
    }

    public static async Task<MatchSaveStateDto> LoadFromFilePathAsync(string fullPath, CancellationToken ct = default)
    {
        if (!File.Exists(fullPath))
            throw new SaveCorruptedException("Tệp lưu JSON đã bị xóa hoặc không tồn tại trên đĩa.");

        try
        {
            var raw = await File.ReadAllTextAsync(fullPath, ct);
            if (string.IsNullOrWhiteSpace(raw))
                throw new SaveCorruptedException("Tệp lưu JSON rỗng.");

            var dto = JsonSerializer.Deserialize<MatchSaveStateDto>(raw, JsonOpts)
                ?? throw new SaveCorruptedException("Không thể giải mã nội dung tệp lưu JSON.");

            if (!string.Equals(dto.SchemaVersion, "2.2.0", StringComparison.Ordinal))
                throw new SaveCorruptedException($"Tệp lưu sai phiên bản schema: '{dto.SchemaVersion}'.");
            if (dto.Player1 is null || dto.Player2 is null || dto.Player1.PlayerId == Guid.Empty || dto.Player2.PlayerId == Guid.Empty)
                throw new SaveCorruptedException("Tệp lưu thiếu cấu trúc người chơi hợp lệ.");
            if (dto.TurnNumber < 1)
                throw new SaveCorruptedException("Tệp lưu có số lượt không hợp lệ.");

            return dto;
        }
        catch (SaveCorruptedException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            throw new SaveCorruptedException($"Tệp lưu JSON bị hỏng cấu trúc cú pháp: {ex.Message}", ex);
        }
        catch (IOException ex)
        {
            throw new SaveCorruptedException($"Không thể đọc tệp lưu JSON: {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<SavedMatchSummaryDto>> ListByOwnerAsync(Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var items = await db.SavedMatches.AsNoTracking()
            .Where(s => s.OwnerPlayerId == ownerPlayerId)
            .OrderByDescending(s => s.SavedAtUtc)
            .ToListAsync(ct);

        return items.Select(s => new SavedMatchSummaryDto(
            s.SaveId, s.SaveName, s.SchemaVersion, s.Mode, s.TurnNumber, s.ViewerLp, s.OpponentLp, s.SavedAtUtc)).ToList();
    }

    public async Task DeleteAsync(Guid saveId, Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var meta = await db.SavedMatches.FirstOrDefaultAsync(s => s.SaveId == saveId, ct);
        if (meta is null) return;
        if (meta.OwnerPlayerId != ownerPlayerId)
            throw new UnauthorizedMatchActionException("Không thể xóa bản lưu của người chơi khác.");

        var fullPath = Path.Combine(_savesDirectory, meta.FileName);
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        db.SavedMatches.Remove(meta);
        await db.SaveChangesAsync(ct);
    }
}
