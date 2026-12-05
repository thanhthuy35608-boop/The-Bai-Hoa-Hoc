# MÔ HÌNH DỮ LIỆU & SCHEMA JSON / SQLITE (`docs/DATA_SCHEMA.md`)

## 1. Dữ liệu ngoài JSON (`data/`, `schemaVersion: "2.2.0"`, kiểm định lúc khởi động)
Toàn bộ đường dẫn được phân giải **tương đối** trong `JsonGameDataCatalog.ResolveDataDirectory` (0 đường dẫn cứng `C:\`/`D:\`).

| Tệp JSON | Số bản ghi | Nguồn Excel chuẩn | Vai trò |
|---|---|---|---|
| `data/cards.json` | **104 thẻ** (35 loại chuẩn + 13 dự phòng + 56 hợp chất mở rộng) | Sheet `Danh sách thẻ V2` (`..._BoSungHopChat_52CauHoi.xlsx`) | Nạp qua `CardFactory` tạo đa hình 6 lớp con `CardDefinition` |
| `data/standard_deck_v2_2.json` | **40 Main + 20 Extra** (`24/5/4/3/4`) | Sheet `Bộ bài chuẩn 1v1` | Kiểm định bắt buộc bằng `DeckValidator` lúc khởi động |
| `data/questions_v2_2.json` | **52 câu hỏi THCS** (4 câu gắn trực tiếp bộ chuẩn) | Sheet `Ngân hàng câu hỏi` | Nạp vào `QuestionDefinition`; đáp án chỉ giữ ở server |
| `data/knowledge_reference.json` | **11 chủ đề THCS** + cảnh báo an toàn | Sheet `Tra cứu kiến thức` | Hiển thị tại tab Tra cứu kiến thức THCS |
| `data/rules_v2_2.json` | 26 tham số luật V2.2 | Sheet `Luật chơi nhanh` + `OPEN_QUESTIONS.md` | Cho phép điều chỉnh luật (LP, timer, `diluteAcidMode`, `allowFirstTurnAttack`) mà không sửa code |
| `data/balance_config.json` | 12 tham số ghép trận, ELO, phòng, AI | Sheet `Hướng dẫn Online` | Cấu hình ELO `K=32`, Rank Tiers, Room TTL `15p`, Reconnect `45s` |

## 2. Schema Lưu/Tải Trận đấu JSON (`MatchSaveStateDto` — `ISaveStorage`)
- Tệp lưu tại thư mục tương đối `saves/save_<saveId>.json`, luôn mang `"schemaVersion": "2.2.0"`.
- Bao gồm trọn vẹn 2 phân hệ: `MatchId`, `Mode`, `Status`, `TurnNumber`, `CurrentPhase`, `ActivePlayerId`, `MatchStartedAtUtc`, `TurnStartedAtUtc`, `TotalPausedSeconds`, `Player1` & `Player2` (LP, cờ lượt/trận, `MainDeck`, `ExtraDeck`, `Hand`, `MonsterSlots`, `SpellTrapSlot`, `Graveyard`, `Modifiers`, `SynthesizedFromInstanceIds`), và `ActionLogs`.
- Khi tệp JSON bị hỏng cú pháp, rỗng, sai `schemaVersion` hoặc thiếu dữ liệu người chơi → `JsonMatchSaveStorage` ném `SaveCorruptedException` (HTTP `422`), tuyệt đối không crash hay làm kẹt hệ thống (kiểm chứng tại `IT_07`).

## 3. Lược đồ SQLite + EF Core (`GameDbContext`)
- **`Players`:** `PlayerId` (PK), `Username` (Unique Index), `PasswordHash` (PBKDF2-SHA256 100k rounds + salt), `DisplayName`, `AvatarKey`, `AudioSettingsJson`, `Rating`, `RankTier`, `MatchesPlayed/Wins/Losses/Draws`, `ChallengesCorrect/Total`.
- **`MatchHistories`:** `MatchId` (PK), `Mode`, `Player1Id`, `Player2Id`, `WinnerPlayerId`, `EndReason`, `FinalLpP1`, `FinalLpP2`, `TotalTurns`, `StartedAtUtc`, `EndedAtUtc`, `ActionLogJson`.
- **`SavedMatches`:** `SaveId` (PK), `OwnerPlayerId` (Index), `SaveName`, `SchemaVersion`, `Mode`, `TurnNumber`, `ViewerLp`, `OpponentLp`, `FileName`, `SavedAtUtc`.
