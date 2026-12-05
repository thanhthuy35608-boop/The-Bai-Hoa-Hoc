# PHÂN CÔNG CÔNG VIỆC TV1 – TV2 & QUY TRÌNH GIT (`docs/TEAM_WORK_SPLIT.md`)

Thiết kế phân công theo **lát dọc cân bằng (Vertical Slices)** thỏa mãn tuyệt đối tiêu chí `1.4`, `2.4`, `4.3–4.6`, `5.1–5.3` của Checklist Nhóm 02 người: **cả TV1 và TV2 đều tự code Domain – Pattern – Thuật toán – Test – UI** với tỷ lệ mã logic **~50% / 50%** (nằm chắc trong khung an toàn `40%–60%`), không có kiểu "1 người code – 1 người làm UI/slide".

---

## 1. Ma trận Phân công TV1 & TV2

| Hạng mục | TV1 – Gameplay Domain, Luật V2.2 & Arena UI (~50%) | TV2 – Player, Online, Deck, AI, Persistence & Lobby UI (~50%) | Hợp đồng chung (`Contracts`) |
|---|---|---|---|
| **Domain Entities (≥13 tổng)** | `CardDefinition` (abstract + 6 lớp con), `CardInstance`, `DuelBoard`, `FieldSlot`, `LifePointManager`, `TurnManager`, `MatchSession` *(13 lớp)* | `PlayerAccount`, `PlayerProfile`, `PlayerRank`, `PlayerStats`, `MatchRoom`, `RoomCode`, `MatchmakingQueue`, `DeckDefinition`, `MatchHistoryEntry` *(9+ lớp)* | `PlayerId`, `CardId`, `CardInstanceId`, `MatchId`, `RoomId`, `RoomCode`, Enums |
| **Thuật toán (≥4, ≥2/TV)** | 1. `SynthesisResolver` (phân loại đơn giản/phức tạp, `CB-∞`, atomic)<br>2. `CombatResolver` (ATK/DEF, direct attack, modifiers, thắng/thua) | 3. `DeckShuffler` (Fisher–Yates độc lập qua `IRandomProvider`)<br>4. `MatchmakingEngine` (ghép cặp theo rating + mở rộng biên theo thời gian) | `IRandomProvider`, `IClockProvider`, `IDeckProvider` |
| **GoF Patterns (≥3, cầu nối)** | • **State** (`ITurnPhaseState`: Draw/Action/Challenge/Battle/Finished)<br>• **Command** (`IGameCommand` + 6 Concrete Commands)<br>• **Strategy** (`ICardEffectHandler` mở rộng hiệu ứng thẻ) | • **Factory Method** (`CardFactory`, `EffectHandlerFactory`)<br>• **Strategy** (`IAiStrategy`: `EasyAiStrategy`, `HardAiStrategy`)<br>• **Observer** (`MatchEventPublisher` / `SignalRGameNotifier` — **cầu nối TV1↔TV2**) | `IGameEventPublisher`, `ICardFactory`, `IAiStrategy` |
| **UML & Sơ đồ động (≥4)** | Đóng góp nửa Gameplay vào **01 UML Class tổng** + 1 State Machine (TurnPhase) + 1 Sequence (Atomic Synthesis) | Đóng góp nửa Player/Online vào **01 UML Class tổng** + 1 State Machine (Room Lifecycle) + 1 Sequence xuyên TV1↔TV2 (Join Room → Shuffle → Start Match → Play Turn) | 01 UML Class tổng thống nhất, 0 trùng lặp lớp |
| **Backend / Infrastructure** | `MatchCommandHandler`, `TurnTimeoutCoordinator`, `MatchHub` gameplay commands, `ActionId` idempotency | `AuthService`, `ProfileService`, `RoomService`, `MatchmakingService`, `DeckCatalogService`, `SaveLoadService` (`ISaveStorage`), SQLite EF Core Repositories, `JsonCatalogLoader` | `IMatchRepository`, `IPlayerRepository`, `ISaveStorage` |
| **React Frontend UI** | `MatchArenaPage` (bám Figma `4:2`), `DuelBoardGrid`, `TacticalActionPad`, `SynthesisModal`, `ChallengeQuestionModal`, `MatchResultModal`, hiệu ứng combat/lượt | `AuthPage`, `MainMenuPage`, `ProfilePage`, `MatchmakingPage`, `PrivateRoomPage`, `RoomLobbyPage`, `DeckCatalogPage` (bám Figma `14:2`/`14:27`), `CardDetailModal` (`14:48`), `HistoryLeaderboardPage`, `SettingsPauseModal`, `AudioManager` | Shared TS Types khớp `Contracts` DTOs |
| **Unit Tests (≥18, ≥9/TV)** | ≥ 12 Unit Tests Pure Core (Synthesis, Balance, Combat, Acid/Trap, Challenge 20s, State Guards, Timeout) + ≥ 2 Fake/Stub cho TV2 (`FakeDeckProvider`, `SpyEventPublisher`) | ≥ 12 Unit Tests Pure Core (Fisher-Yates Shuffle, DeckValidator 40+20, Room Lifecycle, Matchmaking Queue, AI Easy/Hard, Rating) + ≥ 2 Fake/Stub cho TV1 (`FakeMatchSessionFactory`, `InMemorySaveStorage`) | Dùng chung xUnit + chuẩn AAA |
| **Integration, Playtest & Bug Log** | ≥ 4 Integration/Regression Tests (cùng TV2 test Save/Load + Replay + Cross-module), ghi ≥ 3 lỗi thật & sửa, Playtest chéo ≥ 8 ca phần TV2 | ≥ 4 Integration/Regression Tests (Save/Load Round-Trip + Corrupt JSON + Online 2-client Room→Match), ghi ≥ 3 lỗi thật & sửa, Playtest chéo ≥ 8 ca phần TV1 | Tổng ≥ 26 Automated Tests, ≥ 6 Bugs, ≥ 15 Playtest chéo |

---

## 2. Quy trình Git, Branching & Kiểm soát Đóng góp (≥ 24 Commits / ≥ 3 Tuần)

- **Nhánh cố định:** `main` (chỉ nhận PR đã PASS 100% test), `develop` (tích hợp).
- **Nhánh tính năng:**
  - TV1: `feature/tv1-card-domain`, `feature/tv1-synthesis-resolver`, `feature/tv1-combat-effects`, `feature/tv1-turn-state-commands`, `feature/tv1-arena-ui`, `test/tv1-core-unit`.
  - TV2: `feature/tv2-auth-profile`, `feature/tv2-deck-shuffler`, `feature/tv2-rooms-matchmaking`, `feature/tv2-sqlite-saveload`, `feature/tv2-ai-strategies`, `feature/tv2-lobby-catalog-ui`, `test/tv2-unit-integration`.
- **Nguyên tắc PR & Review chéo:** Mọi PR của TV1 do TV2 review (và ngược lại); bắt buộc `dotnet test` + build Frontend xanh trước khi merge; phân bổ tối thiểu **8–10 commits thực chất/tuần** xuyên suốt ≥ 3 tuần (không dồn >60% vào 48h cuối).
- **Kiểm tra tỷ lệ định kỳ:** Chạy `git shortlog -sn --no-merges` và `git blame` trên `src/` (lọc bỏ `docs/`, `assets/`) mỗi cuối tuần để giữ ổn định trong vùng `45%–55%`.

---

## 3. Kế hoạch Chuẩn bị Bảo vệ Sống (Live OCP, Cross-Module LSP & Fault-Injection)

| Phép thử sống tại buổi chấm | Kịch bản chuẩn bị cho TV1 | Kịch bản chuẩn bị cho TV2 |
|---|---|---|
| **Live OCP (tắt AI, 0 sửa lớp cũ)** | Tạo mới 1 lớp `ICardEffectHandler` cho 1 hiệu ứng thẻ dự phòng (vd `ProtectivePaintEffectHandler` cho lá `Sơn bảo vệ`), đăng ký tại Composition Root và chạy thật. | Tạo mới 1 lớp `IAiStrategy` (vd `DefensiveAiStrategy` ưu tiên đặt thế Thủ & tích hợp chất DEF cao), đăng ký tại Factory và chọn chạy thật trên màn Practice AI. |
| **Cross-Module LSP** | Nhận mọi lớp con `CardDefinition` do `CardFactory` (TV2) sinh ra vào `RuleEngine` / `DuelBoard` (TV1) chạy đa hình không `is/as` downcast. | Nhận mọi `DomainEvent` từ `MatchSession` (TV1) qua `IMatchObserver` (TV2) để cập nhật SignalR HUD & `MatchHistory`. |
| **Live Fault-Injection & Debug** | Tiêm lỗi đổi `LP <= 0` thành `LP < 0` hoặc bỏ kiểm tra `CB-∞` trong `SynthesisResolver` → chạy xUnit thấy FAIL đỏ → đặt Breakpoint/Watch chỉ Root Cause & sửa xanh. | Tiêm lỗi bỏ lưu 1 trường trong `JsonMatchSaveStorage` hoặc làm lệch điều kiện `RoomCode` đầy → chạy Integration Test thấy FAIL đỏ → Debug Call Stack & sửa xanh. |
