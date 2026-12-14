using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Infrastructure.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ChemistryCardGame.IntegrationTests;

public sealed class ChemistryApiFactory : WebApplicationFactory<Program>, IDisposable
{
    public string TempDir { get; } = Path.Combine(Path.GetTempPath(), $"hhct_nhom2_it_{Guid.NewGuid():N}");
    public string SavesDir => Path.Combine(TempDir, "saves");

    public ChemistryApiFactory()
    {
        Directory.CreateDirectory(TempDir);
        Directory.CreateDirectory(SavesDir);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            var dbPath = Path.Combine(TempDir, "test_nhom2.db");
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}",
                ["GameData:SavesDirectory"] = SavesDir,
                ["GameData:AiPreAttackDelayMs"] = "0",
                ["Jwt:Secret"] = "IntegrationTest_SuperSecretKey_HoaHocChienThuat_2026!"
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(TempDir))
        {
            try { Directory.Delete(TempDir, recursive: true); } catch { }
        }
    }
}

public sealed class FullStackIntegrationTests : IClassFixture<ChemistryApiFactory>
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ChemistryApiFactory _factory;

    public FullStackIntegrationTests(ChemistryApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, AuthResponseDto Auth)> RegisterAuthenticatedClientAsync(string prefix)
    {
        var client = _factory.CreateClient();
        var user = $"{prefix}_{Guid.NewGuid():N}"[..18];
        var res = await client.PostAsJsonAsync("/api/auth/register", new { username = user, password = "Password123!", displayName = $"HS {prefix}" });
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOpts))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (client, auth);
    }

    [Fact]
    public async Task IT_01_HealthAndCatalog_LoadExact224Cards_188Compounds_40CardDecks_And11KnowledgeTopics()
    {
        var client = _factory.CreateClient();

        var health = await client.GetAsync("/api/health");
        health.EnsureSuccessStatusCode();

        var cards = await client.GetFromJsonAsync<List<CardDefinitionDto>>("/api/catalog/cards", JsonOpts);
        Assert.NotNull(cards);
        Assert.Equal(224, cards!.Count);
        Assert.Equal(36, cards.Count(c => c.DeckSection == DeckSection.MainDeck));
        Assert.Equal(188, cards.Count(c => c.DeckSection == DeckSection.ExtraDeck));
        Assert.Single(cards, c => c.Category == CardCategory.Challenge);

        // Kiểm tra phân loại chất cụ thể (không còn dùng mỗi chữ "Hợp chất" chung chung)
        Assert.Contains(cards, c => c.ChemicalClass == "Oxit axit");
        Assert.Contains(cards, c => c.ChemicalClass == "Oxit bazơ");
        Assert.Contains(cards, c => c.ChemicalClass == "Axit");
        Assert.Contains(cards, c => c.ChemicalClass == "Bazơ");
        Assert.Contains(cards, c => c.ChemicalClass == "Muối");
        Assert.Contains(cards, c => c.ChemicalClass == "Hợp chất hữu cơ");

        var stdDeck = await client.GetFromJsonAsync<StandardDeckDto>("/api/catalog/standard-deck", JsonOpts);
        Assert.NotNull(stdDeck);
        Assert.Equal(40, stdDeck!.MainDeckSize);
        Assert.Equal(188, stdDeck.ExtraDeckSize);
        Assert.NotNull(stdDeck.PresetDecks);
        Assert.True(stdDeck.PresetDecks!.Count >= 3);

        var topics = await client.GetFromJsonAsync<List<KnowledgeTopicDto>>("/api/catalog/knowledge", JsonOpts);
        Assert.NotNull(topics);
        Assert.Equal(11, topics!.Count);
    }

    [Fact]
    public async Task IT_02_AuthSecurityAndPersistentProfileAudio()
    {
        var unauth = _factory.CreateClient();
        var blocked = await unauth.GetAsync("/api/profile/me");
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);

        var (client, auth) = await RegisterAuthenticatedClientAsync("sec");

        var dup = await unauth.PostAsJsonAsync("/api/auth/register", new { username = auth.Profile.Username, password = "Password123!", displayName = "Dup" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        var audioRes = await client.PutAsJsonAsync("/api/profile/audio", new AudioSettingsDto(false, true, 0.2, 0.9, 0.65, true));
        audioRes.EnsureSuccessStatusCode();

        var reloaded = await client.GetFromJsonAsync<PlayerProfileDto>("/api/profile/me", JsonOpts);
        Assert.NotNull(reloaded);
        Assert.False(reloaded!.AudioSettings.BgmEnabled);
        Assert.Equal(0.2, reloaded.AudioSettings.BgmVolume);
        Assert.Equal(0.65, reloaded.AudioSettings.MasterVolume);
        Assert.True(reloaded.AudioSettings.MasterMuted);
    }

    [Fact]
    public async Task IT_03_PrivateRoomTwoPlayers_CreateJoinReadyStartAndPlayTurn()
    {
        var (clientA, authA) = await RegisterAuthenticatedClientAsync("roomA");
        var (clientB, authB) = await RegisterAuthenticatedClientAsync("roomB");

        var createRes = await clientA.PostAsJsonAsync("/api/rooms", new { matchTimeLimitSeconds = 1200, turnTimeLimitSeconds = 90 });
        createRes.EnsureSuccessStatusCode();
        var room = (await createRes.Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;
        Assert.Equal(6, room.RoomCode.Length);
        Assert.Equal(1200, room.MatchTimeLimitSeconds);
        Assert.Equal(90, room.TurnTimeLimitSeconds);

        var joinRes = await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/join", new { });
        joinRes.EnsureSuccessStatusCode();

        await clientA.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        var readyB = await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        readyB.EnsureSuccessStatusCode();
        var started = (await readyB.Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;

        Assert.Equal(RoomStatus.Playing, started.Status);
        Assert.NotNull(started.MatchId);

        var snapA = (await clientA.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{started.MatchId}", JsonOpts))!;
        Assert.Equal(5, snapA.Viewer.MonsterSlots.Count);
        Assert.Equal(2, snapA.Viewer.SpellTrapSlots.Count);
        Assert.False(snapA.AllowSynthesisHints);

        // Kiểm tra endpoint quay lại trận đấu dang dở
        var activeRes = await clientA.GetFromJsonAsync<ActiveMatchResumeDto>("/api/matches/active", JsonOpts);
        Assert.NotNull(activeRes);
        Assert.Equal(started.MatchId, activeRes!.MatchId);

        var activeClient = snapA.ActivePlayerId == authA.Profile.PlayerId ? clientA : clientB;
        var nextExpectedPlayer = snapA.ActivePlayerId == authA.Profile.PlayerId ? authB.Profile.PlayerId : authA.Profile.PlayerId;

        var endRes = await activeClient.PostAsJsonAsync($"/api/matches/{started.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        endRes.EnsureSuccessStatusCode();
        var afterEnd = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        Assert.Equal(2, afterEnd.TurnNumber);
        Assert.Equal(nextExpectedPlayer, afterEnd.ActivePlayerId);
    }

    [Fact]
    public async Task IT_04_QuickMatchQueue_PairsTwoPlayersMasksSecretsAndEnforces60sTurnLimit()
    {
        var (clientA, _) = await RegisterAuthenticatedClientAsync("qmA");
        var (clientB, _) = await RegisterAuthenticatedClientAsync("qmB");

        // Dù client gửi turnTimeLimitSeconds khác 60 -> Đấu nhanh 1v1 vẫn khóa cố định 60s/lượt
        await clientA.PostAsJsonAsync("/api/matchmaking/join", new { matchTimeLimitSeconds = 0, turnTimeLimitSeconds = 120 });
        var resB = await clientB.PostAsJsonAsync("/api/matchmaking/join", new { matchTimeLimitSeconds = 0, turnTimeLimitSeconds = 30 });
        resB.EnsureSuccessStatusCode();
        var statusB = (await resB.Content.ReadFromJsonAsync<MatchmakingStatusDto>(JsonOpts))!;

        Assert.NotNull(statusB.MatchedMatchId);
        var snap = (await clientB.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{statusB.MatchedMatchId}", JsonOpts))!;
        Assert.Equal(5, snap.Viewer.HandCount);
        Assert.Equal(6, snap.HandLimit);
        Assert.Equal(60, snap.TurnTimeLimitSeconds);
        Assert.All(snap.Opponent.Hand, c => Assert.Equal("HIDDEN", c.CardCode));
    }

    [Fact]
    public async Task IT_05_PracticeAiEasyAndHard_RespectSynthesisHintsAndRunFullTurnCycle()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("ai");

        foreach (var diff in new[] { "Easy", "Hard" })
        {
            var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = diff, matchTimeLimitSeconds = 0, turnTimeLimitSeconds = 60 });
            startRes.EnsureSuccessStatusCode();
            var snap = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
            Assert.Equal(4000, snap.Viewer.LifePoints);
            Assert.True(snap.IsUnlimitedMatchTime);
            Assert.Equal(diff == "Easy", snap.AllowSynthesisHints);

            var element = snap.Viewer.Hand.FirstOrDefault(c => c.Category == CardCategory.Element);
            if (element is not null)
            {
                var playRes = await client.PostAsJsonAsync($"/api/matches/{snap.MatchId}/commands", new CommandRequestDto
                {
                    CommandType = GameCommandType.PlayElement,
                    CardInstanceId = element.InstanceId,
                    PreferredPosition = BattlePosition.Attack
                });
                playRes.EnsureSuccessStatusCode();
            }

            var endRes = await client.PostAsJsonAsync($"/api/matches/{snap.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
            endRes.EnsureSuccessStatusCode();
            var afterAi = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
            Assert.Equal(3, afterAi.TurnNumber);
        }
    }

    [Fact]
    public async Task IT_06_SaveLoadJsonRoundTrip_Restores100PercentMatchState()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("save");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var initial = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var el = initial.Viewer.Hand.FirstOrDefault(c => c.Category == CardCategory.Element);
        if (el is not null)
        {
            await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/commands", new CommandRequestDto
            {
                CommandType = GameCommandType.PlayElement,
                CardInstanceId = el.InstanceId,
                PreferredPosition = BattlePosition.Defense
            });
        }
        var endRes = await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        var beforeSave = (await endRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var saveRes = await client.PostAsJsonAsync($"/api/matches/{initial.MatchId}/save", new { saveName = "RoundTripTest" });
        saveRes.EnsureSuccessStatusCode();
        var savedMeta = (await saveRes.Content.ReadFromJsonAsync<SavedMatchSummaryDto>(JsonOpts))!;

        var loadRes = await client.PostAsync($"/api/saves/{savedMeta.SaveId}/load", null);
        loadRes.EnsureSuccessStatusCode();
        var loaded = (await loadRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        Assert.Equal(beforeSave.TurnNumber, loaded.TurnNumber);
        Assert.Equal(beforeSave.Viewer.LifePoints, loaded.Viewer.LifePoints);
        Assert.Equal(beforeSave.Opponent.LifePoints, loaded.Opponent.LifePoints);
        Assert.Equal(beforeSave.Viewer.Hand.Select(h => h.CardCode), loaded.Viewer.Hand.Select(h => h.CardCode));
    }

    [Fact]
    public async Task IT_07_CorruptSaveJson_ThrowsSaveCorruptedExceptionAndReturnsHttp422()
    {
        var corruptPath = Path.Combine(_factory.SavesDir, "corrupt_broken.json");
        await File.WriteAllTextAsync(corruptPath, "{ \"schemaVersion\": \"2.2.0\", BROKEN_JSON!!!");
        await Assert.ThrowsAsync<SaveCorruptedException>(() => JsonMatchSaveStorage.LoadFromFilePathAsync(corruptPath));

        var wrongSchemaPath = Path.Combine(_factory.SavesDir, "wrong_schema.json");
        await File.WriteAllTextAsync(wrongSchemaPath, "{ \"schemaVersion\": \"9.9.9\", \"turnNumber\": 1 }");
        await Assert.ThrowsAsync<SaveCorruptedException>(() => JsonMatchSaveStorage.LoadFromFilePathAsync(wrongSchemaPath));

        var (client, _) = await RegisterAuthenticatedClientAsync("corruptApi");
        var missingLoad = await client.PostAsync($"/api/saves/{Guid.NewGuid()}/load", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingLoad.StatusCode);
    }

    [Fact]
    public async Task IT_08_ReplayRematchCleanReset_AndHistoryRecorded()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("rematch");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var m1 = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var surrRes = await client.PostAsJsonAsync($"/api/matches/{m1.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.Surrender });
        surrRes.EnsureSuccessStatusCode();

        // Sau khi trận kết thúc -> /api/matches/active phải trả về 204 NoContent
        var activeAfterEnd = await client.GetAsync("/api/matches/active");
        Assert.Equal(HttpStatusCode.NoContent, activeAfterEnd.StatusCode);

        var history = await client.GetFromJsonAsync<List<MatchHistoryEntryDto>>("/api/history", JsonOpts);
        Assert.NotNull(history);
        Assert.Contains(history!, h => h.MatchId == m1.MatchId);

        var rematchRes = await client.PostAsync($"/api/matches/{m1.MatchId}/rematch", null);
        rematchRes.EnsureSuccessStatusCode();
        var m2 = (await rematchRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        Assert.NotEqual(m1.MatchId, m2.MatchId);
        Assert.Equal(1, m2.TurnNumber);
        Assert.Equal(4000, m2.Viewer.LifePoints);
        Assert.Empty(m2.Viewer.Graveyard);
    }

    [Fact]
    public async Task IT_09_AntiCheat_RejectsOutOfTurnAndOutsiderAccess()
    {
        var (clientA, authA) = await RegisterAuthenticatedClientAsync("acA");
        var (clientB, _) = await RegisterAuthenticatedClientAsync("acB");
        var (clientOutsider, _) = await RegisterAuthenticatedClientAsync("acC");

        var room = (await (await clientA.PostAsJsonAsync("/api/rooms", new { })).Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;
        await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/join", new { });
        await clientA.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true });
        var started = (await (await clientB.PostAsJsonAsync($"/api/rooms/{room.RoomCode}/ready", new { isReady = true })).Content.ReadFromJsonAsync<RoomSnapshotDto>(JsonOpts))!;

        var outsiderRes = await clientOutsider.GetAsync($"/api/matches/{started.MatchId}");
        Assert.Equal(HttpStatusCode.Forbidden, outsiderRes.StatusCode);

        var snapA = (await clientA.GetFromJsonAsync<MatchSnapshotDto>($"/api/matches/{started.MatchId}", JsonOpts))!;
        var inactiveClient = snapA.ActivePlayerId == authA.Profile.PlayerId ? clientB : clientA;
        var outOfTurnRes = await inactiveClient.PostAsJsonAsync($"/api/matches/{started.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.EndTurn });
        Assert.Equal(HttpStatusCode.Forbidden, outOfTurnRes.StatusCode);
    }

    [Fact]
    public async Task IT_10_Regression_DuplicateActionIdIsIdempotentAndRawJsonHidesChallengeAnswer()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("reg");
        var startRes = await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" });
        var m = (await startRes.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;

        var sameActionId = Guid.NewGuid();
        var cmd = new CommandRequestDto { ActionId = sameActionId, CommandType = GameCommandType.EndTurn };
        var r1 = await client.PostAsJsonAsync($"/api/matches/{m.MatchId}/commands", cmd);
        var s1 = (await r1.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        var r2 = await client.PostAsJsonAsync($"/api/matches/{m.MatchId}/commands", cmd);
        var s2 = (await r2.Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        Assert.Equal(s1.TurnNumber, s2.TurnNumber);
        Assert.Equal(s1.Version, s2.Version);

        var rawJson = await client.GetStringAsync($"/api/matches/{m.MatchId}");
        Assert.DoesNotContain("correctOption", rawJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IT_11_ProfilePrivacyAndAvatarUpload_NeverExposesSchoolClassBirthYearOnLeaderboard()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("priv");
        var updateRes = await client.PutAsJsonAsync("/api/profile/me", new
        {
            displayName = "Học sinh Bảo Mật",
            avatarKey = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=",
            role = "Student",
            schoolName = "THCS Bí Mật 999",
            className = "8A9_SECRET",
            birthYear = 2012
        });
        updateRes.EnsureSuccessStatusCode();
        var prof = (await updateRes.Content.ReadFromJsonAsync<PlayerProfileDto>(JsonOpts))!;
        Assert.Equal("THCS Bí Mật 999", prof.SchoolName);
        Assert.Equal("8A9_SECRET", prof.ClassName);
        Assert.Equal(2012, prof.BirthYear);

        // Kiểm tra API công khai /api/leaderboard tuyệt đối không rò rỉ thông tin riêng tư
        var rawLeaderboard = await client.GetStringAsync("/api/leaderboard?limit=50");
        Assert.Contains("Học sinh Bảo Mật", rawLeaderboard);
        Assert.DoesNotContain("THCS Bí Mật 999", rawLeaderboard);
        Assert.DoesNotContain("8A9_SECRET", rawLeaderboard);
        Assert.DoesNotContain("birthYear", rawLeaderboard, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task IT_12_CustomDeckCrudAndValidation_Enforces40Cards32Elements5Spells3TrapsZeroCompounds()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("deck");
        var myDecks = await client.GetFromJsonAsync<List<CustomDeckDto>>("/api/decks/mine", JsonOpts);
        Assert.NotNull(myDecks);
        var preset = myDecks!.First(d => d.IsPreset);
        Assert.Equal(40, preset.Validation.TotalCards);
        Assert.Equal(32, preset.Validation.ElementCount);
        Assert.Equal(5, preset.Validation.SpellCount);
        Assert.Equal(3, preset.Validation.TrapCount);

        // Bộ bài thiếu lá -> bị chặn 400
        var invalidRes = await client.PostAsJsonAsync("/api/decks", new
        {
            name = "Bộ sai",
            entries = new[] { new { cardCode = "HC22-001", quantity = 3 } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // Tạo bộ bài hợp lệ (clone cấu trúc 32/5/3 từ preset) -> lưu SQLite -> chọn -> xóa
        var createRes = await client.PostAsJsonAsync("/api/decks", new
        {
            name = "Bộ Tùy Chỉnh Chuẩn",
            entries = preset.Entries.Select(e => new { cardCode = e.CardCode, quantity = e.Quantity }).ToList()
        });
        createRes.EnsureSuccessStatusCode();
        var created = (await createRes.Content.ReadFromJsonAsync<CustomDeckDto>(JsonOpts))!;
        Assert.True(created.Validation.IsValid);

        var selectRes = await client.PostAsync($"/api/decks/{created.DeckId}/select", null);
        selectRes.EnsureSuccessStatusCode();

        var delRes = await client.DeleteAsync($"/api/decks/{created.DeckId}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
    }

    [Fact]
    public async Task IT_13_CompoundCollectionStartsLockedAndMasksDetails_AndAiPracticeDoesNotSkewRankedElo()
    {
        var (client, auth) = await RegisterAuthenticatedClientAsync("col");
        var initialRating = auth.Profile.Rating;

        // 188 hợp chất ban đầu bị khóa & ẩn chi tiết
        var rawCol = await client.GetStringAsync("/api/collection/compounds");
        var col = JsonSerializer.Deserialize<CompoundCollectionDto>(rawCol, JsonOpts)!;
        Assert.Equal(188, col.TotalCompounds);
        Assert.Equal(0, col.UnlockedCount);
        Assert.All(col.Items, item => Assert.Null(item.Card));

        // Đấu AI và đầu hàng -> không ảnh hưởng Ranked Elo!
        var m = (await (await client.PostAsJsonAsync("/api/matches/practice", new { difficulty = "Easy" })).Content.ReadFromJsonAsync<MatchSnapshotDto>(JsonOpts))!;
        await client.PostAsJsonAsync($"/api/matches/{m.MatchId}/commands", new CommandRequestDto { CommandType = GameCommandType.Surrender });

        var afterAi = (await client.GetFromJsonAsync<PlayerProfileDto>("/api/profile/me", JsonOpts))!;
        Assert.Equal(initialRating, afterAi.Rating);
        Assert.Equal(0, afterAi.RankedMatchesPlayed);
        Assert.Equal(1, afterAi.AiMatchesPlayed);
    }

    [Fact]
    public async Task IT_14_OnlineRankedMatch_UpdatesEloOnceForWinnerAndLoser()
    {
        var (clientA, authA) = await RegisterAuthenticatedClientAsync("eloA");
        var (clientB, authB) = await RegisterAuthenticatedClientAsync("eloB");

        await clientA.PostAsJsonAsync("/api/matchmaking/join", new { });
        var qB = (await (await clientB.PostAsJsonAsync("/api/matchmaking/join", new { })).Content.ReadFromJsonAsync<MatchmakingStatusDto>(JsonOpts))!;
        var matchId = qB.MatchedMatchId!.Value;

        // Player A đầu hàng -> Player B thắng Ranked
        var surr = await clientA.PostAsJsonAsync($"/api/matches/{matchId}/commands", new CommandRequestDto { CommandType = GameCommandType.Surrender });
        surr.EnsureSuccessStatusCode();

        var profA = (await clientA.GetFromJsonAsync<PlayerProfileDto>("/api/profile/me", JsonOpts))!;
        var profB = (await clientB.GetFromJsonAsync<PlayerProfileDto>("/api/profile/me", JsonOpts))!;

        Assert.Equal(1, profA.RankedMatchesPlayed);
        Assert.Equal(1, profB.RankedMatchesPlayed);
        Assert.True(profB.Rating > authB.Profile.Rating);
        Assert.True(profA.Rating < authA.Profile.Rating);
        Assert.Equal(1, profB.RankedWins);
        Assert.Equal(1, profA.RankedLosses);
    }

    [Fact]
    public async Task IT_15_ThreePresetDecks_RespectRuleAndMaxCopies_AndCoverAll25ElementsAnd188Compounds()
    {
        var (client, _) = await RegisterAuthenticatedClientAsync("presets");

        var allCards = (await client.GetFromJsonAsync<List<CardDefinitionDto>>("/api/catalog/cards", JsonOpts))!;
        var cardByCode = allCards.ToDictionary(c => c.CardCode, StringComparer.OrdinalIgnoreCase);
        var allElements = allCards.Where(c => c.Category == CardCategory.Element).ToList();
        var allCompounds = allCards.Where(c => c.Category == CardCategory.Compound).ToList();
        Assert.Equal(25, allElements.Count);
        Assert.Equal(188, allCompounds.Count);

        var decks = (await client.GetFromJsonAsync<List<CustomDeckDto>>("/api/decks/mine", JsonOpts))!;
        var presets = decks.Where(d => d.IsPreset).ToList();
        Assert.Equal(3, presets.Count);

        var coveredElementSymbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var coveredCompoundCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var preset in presets)
        {
            Assert.True(preset.Validation.IsValid, string.Join(" | ", preset.Validation.Errors));
            Assert.Equal(40, preset.Validation.TotalCards);
            Assert.Equal(32, preset.Validation.ElementCount);
            Assert.Equal(5, preset.Validation.SpellCount);
            Assert.Equal(3, preset.Validation.TrapCount);
            Assert.Equal(0, preset.Validation.InvalidCategoryCount);

            var presetSymbols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in preset.Entries)
            {
                var def = cardByCode[entry.CardCode];
                Assert.InRange(entry.Quantity, 1, def.MaxCopies);
                Assert.True(def.StandardQuantity >= entry.Quantity,
                    $"Preset '{preset.DeckId}' dùng {entry.CardCode} x{entry.Quantity} vượt cột Số lượng ({def.StandardQuantity}) trong Excel.");
                if (def.Category == CardCategory.Element)
                {
                    presetSymbols.Add(def.Formula);
                    coveredElementSymbols.Add(def.Formula);
                }
            }

            foreach (var cp in allCompounds)
            {
                if (cp.Synthesis is not null && cp.Synthesis.RequiredElements.All(req => presetSymbols.Contains(req)))
                    coveredCompoundCodes.Add(cp.CardCode);
            }
        }

        Assert.Equal(25, coveredElementSymbols.Count);
        Assert.Equal(188, coveredCompoundCodes.Count);
    }
}
