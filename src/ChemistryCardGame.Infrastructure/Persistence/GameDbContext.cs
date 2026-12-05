using ChemistryCardGame.Contracts;
using Microsoft.EntityFrameworkCore;

namespace ChemistryCardGame.Infrastructure.Persistence;

public sealed class PlayerEntity
{
    public Guid PlayerId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public PlayerPresenceStatus PresenceStatus { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string AvatarKey { get; set; } = "avatar-player";
    public PlayerRole Role { get; set; } = PlayerRole.Student;
    public string? SchoolName { get; set; }
    public string? ClassName { get; set; }
    public int? BirthYear { get; set; }
    public string ActiveDeckId { get; set; } = "StandardDeckV2_2";
    public string AudioSettingsJson { get; set; } = string.Empty;
    public int Rating { get; set; } = 1000;
    public string RankTier { get; set; } = "Đồng II";
    public DateTime RankUpdatedAtUtc { get; set; }
    public int MatchesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public int RankedMatchesPlayed { get; set; }
    public int RankedWins { get; set; }
    public int RankedLosses { get; set; }
    public int RankedDraws { get; set; }
    public int AiMatchesPlayed { get; set; }
    public int AiWins { get; set; }
    public int AiLosses { get; set; }
    public int CurrentWinStreak { get; set; }
    public int BestWinStreak { get; set; }
    public int ChallengesCorrect { get; set; }
    public int ChallengesTotal { get; set; }
}

public sealed class CustomDeckEntity
{
    public string DeckId { get; set; } = string.Empty;
    public Guid OwnerPlayerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EntriesJson { get; set; } = "[]";
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class PlayerUnlockedCardEntity
{
    public int Id { get; set; }
    public Guid PlayerId { get; set; }
    public string CardCode { get; set; } = string.Empty;
    public DateTime UnlockedAtUtc { get; set; }
    public int SynthesisCount { get; set; } = 1;
}

public sealed class MatchHistoryEntity
{
    public Guid MatchId { get; set; }
    public MatchMode Mode { get; set; }
    public Guid Player1Id { get; set; }
    public string Player1Name { get; set; } = string.Empty;
    public Guid Player2Id { get; set; }
    public string Player2Name { get; set; } = string.Empty;
    public Guid? WinnerPlayerId { get; set; }
    public string? WinnerName { get; set; }
    public MatchEndReason EndReason { get; set; }
    public int FinalLpP1 { get; set; }
    public int FinalLpP2 { get; set; }
    public int TotalTurns { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime EndedAtUtc { get; set; }
    public string ActionLogJson { get; set; } = "[]";
}

public sealed class SavedMatchIndexEntity
{
    public Guid SaveId { get; set; }
    public Guid OwnerPlayerId { get; set; }
    public string SaveName { get; set; } = string.Empty;
    public string SchemaVersion { get; set; } = "2.2.0";
    public MatchMode Mode { get; set; }
    public int TurnNumber { get; set; }
    public int ViewerLp { get; set; }
    public int OpponentLp { get; set; }
    public string FileName { get; set; } = string.Empty;
    public DateTime SavedAtUtc { get; set; }
}

public sealed class GameDbContext : DbContext
{
    public DbSet<PlayerEntity> Players => Set<PlayerEntity>();
    public DbSet<CustomDeckEntity> CustomDecks => Set<CustomDeckEntity>();
    public DbSet<PlayerUnlockedCardEntity> PlayerUnlockedCards => Set<PlayerUnlockedCardEntity>();
    public DbSet<MatchHistoryEntity> MatchHistories => Set<MatchHistoryEntity>();
    public DbSet<SavedMatchIndexEntity> SavedMatches => Set<SavedMatchIndexEntity>();

    public GameDbContext(DbContextOptions<GameDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerEntity>(e =>
        {
            e.HasKey(x => x.PlayerId);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(64).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(64).IsRequired();
        });

        modelBuilder.Entity<CustomDeckEntity>(e =>
        {
            e.HasKey(x => x.DeckId);
            e.HasIndex(x => x.OwnerPlayerId);
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<PlayerUnlockedCardEntity>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.PlayerId, x.CardCode }).IsUnique();
            e.Property(x => x.CardCode).HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<MatchHistoryEntity>(e =>
        {
            e.HasKey(x => x.MatchId);
            e.HasIndex(x => x.Player1Id);
            e.HasIndex(x => x.Player2Id);
            e.HasIndex(x => x.EndedAtUtc);
        });

        modelBuilder.Entity<SavedMatchIndexEntity>(e =>
        {
            e.HasKey(x => x.SaveId);
            e.HasIndex(x => x.OwnerPlayerId);
        });
    }

    /// <summary>
    /// Đảm bảo cơ sở dữ liệu SQLite cũ tự động bổ sung các cột/bảng mới an toàn mà không mất dữ liệu tài khoản cũ.
    /// </summary>
    public async Task EnsureSchemaUpgradedAsync(CancellationToken ct = default)
    {
        await Database.EnsureCreatedAsync(ct);

        var conn = Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);
        try
        {
            var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('Players');";
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    existingCols.Add(reader.GetString(1));
                }
            }

            var migrations = new (string Col, string AlterSql)[]
            {
                ("Role", "ALTER TABLE Players ADD COLUMN Role INTEGER NOT NULL DEFAULT 1;"),
                ("SchoolName", "ALTER TABLE Players ADD COLUMN SchoolName TEXT NULL;"),
                ("ClassName", "ALTER TABLE Players ADD COLUMN ClassName TEXT NULL;"),
                ("BirthYear", "ALTER TABLE Players ADD COLUMN BirthYear INTEGER NULL;"),
                ("ActiveDeckId", "ALTER TABLE Players ADD COLUMN ActiveDeckId TEXT NOT NULL DEFAULT 'StandardDeckV2_2';"),
                ("RankedMatchesPlayed", "ALTER TABLE Players ADD COLUMN RankedMatchesPlayed INTEGER NOT NULL DEFAULT 0;"),
                ("RankedWins", "ALTER TABLE Players ADD COLUMN RankedWins INTEGER NOT NULL DEFAULT 0;"),
                ("RankedLosses", "ALTER TABLE Players ADD COLUMN RankedLosses INTEGER NOT NULL DEFAULT 0;"),
                ("RankedDraws", "ALTER TABLE Players ADD COLUMN RankedDraws INTEGER NOT NULL DEFAULT 0;"),
                ("AiMatchesPlayed", "ALTER TABLE Players ADD COLUMN AiMatchesPlayed INTEGER NOT NULL DEFAULT 0;"),
                ("AiWins", "ALTER TABLE Players ADD COLUMN AiWins INTEGER NOT NULL DEFAULT 0;"),
                ("AiLosses", "ALTER TABLE Players ADD COLUMN AiLosses INTEGER NOT NULL DEFAULT 0;"),
                ("CurrentWinStreak", "ALTER TABLE Players ADD COLUMN CurrentWinStreak INTEGER NOT NULL DEFAULT 0;"),
                ("BestWinStreak", "ALTER TABLE Players ADD COLUMN BestWinStreak INTEGER NOT NULL DEFAULT 0;")
            };

            foreach (var (col, sql) in migrations)
            {
                if (!existingCols.Contains(col))
                {
                    await using var alter = conn.CreateCommand();
                    alter.CommandText = sql;
                    await alter.ExecuteNonQueryAsync(ct);
                }
            }

            await using (var tbl1 = conn.CreateCommand())
            {
                tbl1.CommandText = """
                    CREATE TABLE IF NOT EXISTS CustomDecks (
                        DeckId TEXT NOT NULL CONSTRAINT PK_CustomDecks PRIMARY KEY,
                        OwnerPlayerId TEXT NOT NULL,
                        Name TEXT NOT NULL,
                        EntriesJson TEXT NOT NULL,
                        UpdatedAtUtc TEXT NOT NULL
                    );
                    CREATE INDEX IF NOT EXISTS IX_CustomDecks_OwnerPlayerId ON CustomDecks (OwnerPlayerId);
                    """;
                await tbl1.ExecuteNonQueryAsync(ct);
            }

            await using (var tbl2 = conn.CreateCommand())
            {
                tbl2.CommandText = """
                    CREATE TABLE IF NOT EXISTS PlayerUnlockedCards (
                        Id INTEGER NOT NULL CONSTRAINT PK_PlayerUnlockedCards PRIMARY KEY AUTOINCREMENT,
                        PlayerId TEXT NOT NULL,
                        CardCode TEXT NOT NULL,
                        UnlockedAtUtc TEXT NOT NULL,
                        SynthesisCount INTEGER NOT NULL DEFAULT 1
                    );
                    CREATE UNIQUE INDEX IF NOT EXISTS IX_PlayerUnlockedCards_PlayerId_CardCode ON PlayerUnlockedCards (PlayerId, CardCode);
                    """;
                await tbl2.ExecuteNonQueryAsync(ct);
            }
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }
}
