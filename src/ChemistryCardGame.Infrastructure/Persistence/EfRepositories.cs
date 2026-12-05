using System.Text.Json;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Common;
using ChemistryCardGame.Core.Players;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class EfPlayerRepository : IPlayerRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;
    private readonly BalanceConfig _balance;

    public EfPlayerRepository(IDbContextFactory<GameDbContext> factory, IGameDataCatalog catalog)
    {
        _factory = factory;
        _balance = catalog.Balance;
    }

    public async Task<PlayerAccount?> GetByIdAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.PlayerId == playerId, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task<PlayerAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalized = username.Trim().ToLowerInvariant();
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Username == normalized, ct);
        return entity is null ? null : MapToDomain(entity);
    }

    public async Task AddAsync(PlayerAccount account, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Players.Add(MapToEntity(account));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PlayerAccount account, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var entity = await db.Players.FirstOrDefaultAsync(p => p.PlayerId == account.PlayerId, ct);
        if (entity is null)
        {
            db.Players.Add(MapToEntity(account));
        }
        else
        {
            entity.LastSeenAtUtc = account.LastSeenAtUtc;
            entity.PresenceStatus = account.PresenceStatus;
            entity.DisplayName = account.Profile.DisplayName;
            entity.AvatarKey = account.Profile.AvatarKey;
            entity.Role = account.Profile.Role;
            entity.SchoolName = account.Profile.SchoolName;
            entity.ClassName = account.Profile.ClassName;
            entity.BirthYear = account.Profile.BirthYear;
            entity.ActiveDeckId = account.Profile.ActiveDeckId;
            entity.AudioSettingsJson = JsonSerializer.Serialize(account.Profile.AudioSettings);
            entity.Rating = account.Rank.Rating;
            entity.RankTier = account.Rank.RankTier;
            entity.RankUpdatedAtUtc = account.Rank.UpdatedAtUtc;
            entity.MatchesPlayed = account.Stats.MatchesPlayed;
            entity.Wins = account.Stats.Wins;
            entity.Losses = account.Stats.Losses;
            entity.Draws = account.Stats.Draws;
            entity.RankedMatchesPlayed = account.Stats.RankedMatchesPlayed;
            entity.RankedWins = account.Stats.RankedWins;
            entity.RankedLosses = account.Stats.RankedLosses;
            entity.RankedDraws = account.Stats.RankedDraws;
            entity.AiMatchesPlayed = account.Stats.AiMatchesPlayed;
            entity.AiWins = account.Stats.AiWins;
            entity.AiLosses = account.Stats.AiLosses;
            entity.CurrentWinStreak = account.Stats.CurrentWinStreak;
            entity.BestWinStreak = account.Stats.BestWinStreak;
            entity.ChallengesCorrect = account.Stats.ChallengesCorrect;
            entity.ChallengesTotal = account.Stats.ChallengesTotal;
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<LeaderboardEntryDto>> GetLeaderboardAsync(
        int limit = 50,
        string? search = null,
        string? tierGroup = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var allRanked = await db.Players.AsNoTracking()
            .OrderByDescending(p => p.Rating)
            .ThenByDescending(p => p.RankedWins)
            .ThenByDescending(p => p.Wins)
            .ToListAsync(ct);

        var rankedWithPos = allRanked.Select((p, idx) =>
        {
            var tierInfo = _balance.GetTierByName(p.RankTier);
            var nextTier = _balance.GetNextTier(p.RankTier);
            var matchesForRate = p.RankedMatchesPlayed > 0 ? p.RankedMatchesPlayed : p.MatchesPlayed;
            var winsForRate = p.RankedMatchesPlayed > 0 ? p.RankedWins : p.Wins;
            var winRate = matchesForRate > 0 ? Math.Round((double)winsForRate / matchesForRate * 100.0, 1) : 0.0;

            return (
                Group: tierInfo.Group,
                Dto: new LeaderboardEntryDto(
                    idx + 1,
                    p.PlayerId,
                    p.DisplayName,
                    p.AvatarKey,
                    p.Rating,
                    p.RankTier,
                    p.MatchesPlayed,
                    p.Wins,
                    p.Losses,
                    p.Draws,
                    winRate,
                    p.CurrentWinStreak,
                    tierInfo.Icon,
                    tierInfo.ColorHex,
                    nextTier?.Name,
                    nextTier?.MinRating,
                    p.RankedMatchesPlayed)
            );
        });

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rankedWithPos = rankedWithPos.Where(x => x.Dto.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(tierGroup) && !tierGroup.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            var tg = tierGroup.Trim();
            rankedWithPos = rankedWithPos.Where(x => x.Group.Equals(tg, StringComparison.OrdinalIgnoreCase));
        }

        return rankedWithPos
            .Take(Math.Clamp(limit, 1, 100))
            .Select(x => x.Dto)
            .ToList();
    }

    private PlayerAccount MapToDomain(PlayerEntity e)
    {
        AudioSettingsDto? audio = null;
        if (!string.IsNullOrWhiteSpace(e.AudioSettingsJson))
        {
            try { audio = JsonSerializer.Deserialize<AudioSettingsDto>(e.AudioSettingsJson); }
            catch (JsonException) { audio = null; }
        }

        var profile = new PlayerProfile(
            e.DisplayName, e.AvatarKey, audio,
            e.Role, e.SchoolName, e.ClassName, e.BirthYear,
            string.IsNullOrWhiteSpace(e.ActiveDeckId) ? "StandardDeckV2_2" : e.ActiveDeckId);
        var rank = new PlayerRank(e.Rating, e.RankTier, e.RankUpdatedAtUtc);
        var stats = new PlayerStats(
            e.MatchesPlayed, e.Wins, e.Losses, e.Draws, e.ChallengesCorrect, e.ChallengesTotal,
            e.RankedMatchesPlayed, e.RankedWins, e.RankedLosses, e.RankedDraws,
            e.AiMatchesPlayed, e.AiWins, e.AiLosses,
            e.CurrentWinStreak, e.BestWinStreak);
        return new PlayerAccount(e.PlayerId, e.Username, e.PasswordHash, e.DisplayName, e.CreatedAtUtc, _balance, e.AvatarKey, profile, rank, stats);
    }

    private static PlayerEntity MapToEntity(PlayerAccount a) => new()
    {
        PlayerId = a.PlayerId,
        Username = a.Username,
        PasswordHash = a.PasswordHash,
        CreatedAtUtc = a.CreatedAtUtc,
        LastSeenAtUtc = a.LastSeenAtUtc,
        PresenceStatus = a.PresenceStatus,
        DisplayName = a.Profile.DisplayName,
        AvatarKey = a.Profile.AvatarKey,
        Role = a.Profile.Role,
        SchoolName = a.Profile.SchoolName,
        ClassName = a.Profile.ClassName,
        BirthYear = a.Profile.BirthYear,
        ActiveDeckId = a.Profile.ActiveDeckId,
        AudioSettingsJson = JsonSerializer.Serialize(a.Profile.AudioSettings),
        Rating = a.Rank.Rating,
        RankTier = a.Rank.RankTier,
        RankUpdatedAtUtc = a.Rank.UpdatedAtUtc,
        MatchesPlayed = a.Stats.MatchesPlayed,
        Wins = a.Stats.Wins,
        Losses = a.Stats.Losses,
        Draws = a.Stats.Draws,
        RankedMatchesPlayed = a.Stats.RankedMatchesPlayed,
        RankedWins = a.Stats.RankedWins,
        RankedLosses = a.Stats.RankedLosses,
        RankedDraws = a.Stats.RankedDraws,
        AiMatchesPlayed = a.Stats.AiMatchesPlayed,
        AiWins = a.Stats.AiWins,
        AiLosses = a.Stats.AiLosses,
        CurrentWinStreak = a.Stats.CurrentWinStreak,
        BestWinStreak = a.Stats.BestWinStreak,
        ChallengesCorrect = a.Stats.ChallengesCorrect,
        ChallengesTotal = a.Stats.ChallengesTotal
    };
}

public sealed class EfCustomDeckRepository : ICustomDeckRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;

    public EfCustomDeckRepository(IDbContextFactory<GameDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<StoredCustomDeck>> ListByOwnerAsync(Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.CustomDecks.AsNoTracking()
            .Where(d => d.OwnerPlayerId == ownerPlayerId)
            .OrderByDescending(d => d.UpdatedAtUtc)
            .ToListAsync(ct);

        return rows.Select(Map).ToList();
    }

    public async Task<StoredCustomDeck?> GetByIdAsync(string deckId, Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var row = await db.CustomDecks.AsNoTracking()
            .FirstOrDefaultAsync(d => d.DeckId == deckId && d.OwnerPlayerId == ownerPlayerId, ct);
        return row is null ? null : Map(row);
    }

    public async Task<StoredCustomDeck> UpsertAsync(StoredCustomDeck deck, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.CustomDecks.FirstOrDefaultAsync(d => d.DeckId == deck.DeckId && d.OwnerPlayerId == deck.OwnerPlayerId, ct);
        var entriesJson = JsonSerializer.Serialize(deck.Entries);
        if (existing is null)
        {
            db.CustomDecks.Add(new CustomDeckEntity
            {
                DeckId = deck.DeckId,
                OwnerPlayerId = deck.OwnerPlayerId,
                Name = deck.Name,
                EntriesJson = entriesJson,
                UpdatedAtUtc = deck.UpdatedAtUtc
            });
        }
        else
        {
            existing.Name = deck.Name;
            existing.EntriesJson = entriesJson;
            existing.UpdatedAtUtc = deck.UpdatedAtUtc;
        }
        await db.SaveChangesAsync(ct);
        return deck;
    }

    public async Task DeleteAsync(string deckId, Guid ownerPlayerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.CustomDecks.FirstOrDefaultAsync(d => d.DeckId == deckId && d.OwnerPlayerId == ownerPlayerId, ct);
        if (existing is not null)
        {
            db.CustomDecks.Remove(existing);
            await db.SaveChangesAsync(ct);
        }
    }

    private static StoredCustomDeck Map(CustomDeckEntity e)
    {
        List<CustomDeckEntryRequest> entries;
        try { entries = JsonSerializer.Deserialize<List<CustomDeckEntryRequest>>(e.EntriesJson) ?? new(); }
        catch (JsonException) { entries = new(); }
        return new StoredCustomDeck(e.DeckId, e.OwnerPlayerId, e.Name, entries, e.UpdatedAtUtc);
    }
}

public sealed class EfUnlockCollectionRepository : IUnlockCollectionRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;

    public EfUnlockCollectionRepository(IDbContextFactory<GameDbContext> factory) => _factory = factory;

    public async Task<IReadOnlyList<PlayerUnlockedCardRecord>> GetUnlockedByPlayerAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.PlayerUnlockedCards.AsNoTracking()
            .Where(u => u.PlayerId == playerId)
            .ToListAsync(ct);

        return rows.Select(u => new PlayerUnlockedCardRecord(u.CardCode, u.UnlockedAtUtc, u.SynthesisCount)).ToList();
    }

    public async Task<int> GetUnlockedCountAsync(Guid playerId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.PlayerUnlockedCards.AsNoTracking().CountAsync(u => u.PlayerId == playerId, ct);
    }

    public async Task<bool> RecordCompoundSynthesisAsync(Guid playerId, string cardCode, DateTime utcNow, CancellationToken ct = default)
    {
        var normalized = cardCode.Trim().ToUpperInvariant();
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.PlayerUnlockedCards.FirstOrDefaultAsync(
            u => u.PlayerId == playerId && u.CardCode == normalized, ct);

        if (existing is null)
        {
            db.PlayerUnlockedCards.Add(new PlayerUnlockedCardEntity
            {
                PlayerId = playerId,
                CardCode = normalized,
                UnlockedAtUtc = utcNow,
                SynthesisCount = 1
            });
            await db.SaveChangesAsync(ct);
            return true;
        }

        existing.SynthesisCount++;
        await db.SaveChangesAsync(ct);
        return false;
    }
}

public sealed class EfMatchHistoryRepository : IMatchHistoryRepository
{
    private readonly IDbContextFactory<GameDbContext> _factory;

    public EfMatchHistoryRepository(IDbContextFactory<GameDbContext> factory)
    {
        _factory = factory;
    }

    public async Task AddAsync(MatchHistoryEntryDto entry, string actionLogJson, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        if (await db.MatchHistories.AnyAsync(h => h.MatchId == entry.MatchId, ct))
            return;

        db.MatchHistories.Add(new MatchHistoryEntity
        {
            MatchId = entry.MatchId,
            Mode = entry.Mode,
            Player1Id = entry.Player1Id,
            Player1Name = entry.Player1Name,
            Player2Id = entry.Player2Id,
            Player2Name = entry.Player2Name,
            WinnerPlayerId = entry.WinnerPlayerId,
            WinnerName = entry.WinnerName,
            EndReason = entry.EndReason,
            FinalLpP1 = entry.FinalLpP1,
            FinalLpP2 = entry.FinalLpP2,
            TotalTurns = entry.TotalTurns,
            StartedAtUtc = entry.StartedAtUtc,
            EndedAtUtc = entry.EndedAtUtc,
            ActionLogJson = actionLogJson
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MatchHistoryEntryDto>> GetByPlayerIdAsync(Guid playerId, int limit = 30, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rows = await db.MatchHistories.AsNoTracking()
            .Where(h => h.Player1Id == playerId || h.Player2Id == playerId)
            .OrderByDescending(h => h.EndedAtUtc)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(ct);

        return rows.Select(MapDto).ToList();
    }

    public async Task<(MatchHistoryEntryDto Entry, IReadOnlyList<ActionLogEntryDto> Logs)?> GetDetailAsync(Guid matchId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var row = await db.MatchHistories.AsNoTracking().FirstOrDefaultAsync(h => h.MatchId == matchId, ct);
        if (row is null) return null;

        IReadOnlyList<ActionLogEntryDto> logs;
        try
        {
            logs = JsonSerializer.Deserialize<List<ActionLogEntryDto>>(row.ActionLogJson) ?? new List<ActionLogEntryDto>();
        }
        catch (JsonException)
        {
            logs = Array.Empty<ActionLogEntryDto>();
        }

        return (MapDto(row), logs);
    }

    private static MatchHistoryEntryDto MapDto(MatchHistoryEntity h) => new(
        h.MatchId, h.Mode, h.Player1Id, h.Player1Name, h.Player2Id, h.Player2Name,
        h.WinnerPlayerId, h.WinnerName, h.EndReason, h.FinalLpP1, h.FinalLpP2,
        h.TotalTurns, h.StartedAtUtc, h.EndedAtUtc);
}
