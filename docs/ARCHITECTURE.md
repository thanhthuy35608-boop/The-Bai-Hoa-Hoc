# KIẾN TRÚC HỆ THỐNG, MÔ HÌNH MIỀN, THUẬT TOÁN & GOF PATTERNS (`docs/ARCHITECTURE.md`)

**Dự án:** Hóa Học Chiến Thuật (Web Game 1v1 Online + AI — Nhóm 02 người, MI4090)  
**Kiểm tra môi trường thực tế (`dotnet --info`):**
- `.NET SDK`: **`10.0.401`** (`net10.0` — tương thích LTS mới nhất cài sẵn trên máy).
- `ASP.NET Core Runtime`: `10.0.12`.
- `Node.js / npm`: **Chưa cài trên máy** (`winget.exe` có sẵn — xem `OQ-03` để duyệt cài Node.js LTS cho React + TypeScript + Vite trước khi sang Giai đoạn B).

---

## 1. Kiến trúc Phân tầng (Clean Architecture 4 Tầng + Ranh giới TV1–TV2)

Tuân thủ tuyệt đối nguyên tắc **Core C# thuần (0% phụ thuộc Web/SignalR/EF/SQLite/UI)** và **Server Authoritative**:

```mermaid
flowchart TB
    subgraph Client["Tầng Presentation Web (ChemistryCardGame.Client — React + TS + Vite)"]
        UI1["TV1 UI Slice: MatchArena, DuelBoard, SynthesisModal, ChallengeModal, CardCombatFX"]
        UI2["TV2 UI Slice: Auth, MainMenu, Profile, Matchmaking, RoomLobby, DeckCatalog, History, Settings, AudioService"]
    end

    subgraph WebApi["Tầng Transport & Composition Root (ChemistryCardGame.WebApi)"]
        CTRL["REST Controllers: Auth, Profile, Decks, Cards, Rooms, Matchmaking, History, Saves"]
        HUB["SignalR MatchHub & LobbyHub (Realtime + Reconnect + ActionId Guard)"]
        DI["Program.cs (Composition Root — DI Wiring, JWT Auth, ExceptionMiddleware)"]
    end

    subgraph Contracts["Hợp đồng Dùng chung (ChemistryCardGame.Contracts)"]
        CON["Shared IDs, DTOs, Enums, Command Requests, IGameEventPublisher, Domain Events"]
    end

    subgraph Application["Tầng Điều phối Use Case (ChemistryCardGame.Application)"]
        APP1["TV1 Services: MatchCommandHandler, TurnTimeoutCoordinator, ReplayService"]
        APP2["TV2 Services: AuthService, ProfileService, RoomService, MatchmakingService, DeckCatalogService, SaveLoadService"]
    end

    subgraph Core["Tầng Lõi OOP Thuần (ChemistryCardGame.Core — 0% Web/DB/UI)"]
        CORE1["TV1 Gameplay Domain: MatchSession, DuelBoard, FieldSlot, TurnManager, LifePointManager, RuleEngine, CombatResolver, SynthesisResolver, EffectResolver, QuestionResolver, State/Command Patterns"]
        CORE2["TV2 Player/Meta Domain: PlayerAccount, PlayerProfile, PlayerRank, DeckDefinition, CardFactory, DeckValidator, DeckShuffler, MatchmakingEngine, MatchRoom, RoomCode, AiStrategies (Easy/Hard), Observer EventBus"]
    end

    subgraph Infra["Tầng Hạ tầng (ChemistryCardGame.Infrastructure)"]
        EF["SQLite + EF Core Repositories (IPlayerRepository, IMatchRepository, IRoomRepository)"]
        JSON["JsonCatalogLoader (data/*.json) & JsonSaveStorage (ISaveStorage + Schema Version)"]
        SIG["SignalRGameNotifier (implements IGameEventPublisher) & SecureRandomProvider"]
    end

    Client <--> WebApi
    WebApi --> Application
    WebApi --> Infra
    Application --> Core
    Application --> Contracts
    Infra -. implements .-> Application
    Infra -. implements .-> Core
    CORE1 <--> CON
    CORE2 <--> CON
```

### Quy tắc phụ thuộc & Kiểm toán `using`
- `ChemistryCardGame.Core`: **0 `using`** tới `Microsoft.AspNetCore.*`, `Microsoft.EntityFrameworkCore.*`, `Microsoft.Data.Sqlite`, SignalR hay React. Biên dịch và chạy Unit Test độc lập `< 1s`.
- **0 Circular Dependency** giữa các tầng và giữa 2 phân hệ TV1–TV2: TV1 và TV2 giao tiếp qua Interface/Event (`IGameEventPublisher`, `ICardCatalogProvider`, `IDeckProvider`, `IRandomProvider`, `ISaveStorage`) được tiêm qua **Constructor Injection** tại `Program.cs`.

---

## 2. Cấu trúc Thư mục Project Chuẩn Nhóm 2

*(Đề xuất khởi tạo tại thư mục sạch theo lựa chọn ở `OQ-04` sau khi nhóm duyệt Giai đoạn A)*

```text
HoaHocChienThuat_Nhom2/
├── ChemistryCardGame.sln
├── README.md
├── .env.example
├── .gitignore                          # Loại trừ bin/, obj/, node_modules/, dist/, *.db, .env, Library/, Temp/
├── data/                               # Dữ liệu ngoài có schema version (sửa không cần build lại)
│   ├── cards.json
│   ├── standard_deck_v2_2.json
│   ├── questions_v2_2.json
│   ├── rules_v2_2.json
│   └── balance_config.json
├── src/
│   ├── ChemistryCardGame.Contracts/    # Shared DTOs, Event Contracts, Enums
│   ├── ChemistryCardGame.Core/         # Pure C# OOP Domain (TV1: Gameplay/, TV2: Players/, Decks/, Matchmaking/, Ai/)
│   ├── ChemistryCardGame.Application/  # Use Case Services & Ports/Interfaces
│   ├── ChemistryCardGame.Infrastructure/ # SQLite EF Core, JsonCatalogLoader, JsonSaveStorage, SignalR Adapter, Auth
│   ├── ChemistryCardGame.WebApi/       # REST Controllers, SignalR Hubs, Middleware, Composition Root
│   └── ChemistryCardGame.Client/       # React + TypeScript + Vite (UI thuần theo Figma + AudioManager)
├── tests/
│   ├── ChemistryCardGame.Core.Tests/        # >= 18 Pure Unit Tests (TV1 >= 9, TV2 >= 9) + Fake/Stub
│   ├── ChemistryCardGame.Application.Tests/ # Cross-module Mock tests (mỗi TV >= 2 Mock phân hệ bạn)
│   └── ChemistryCardGame.IntegrationTests/  # >= 8 Integration/Regression (Save/Load + Corrupt + TV1↔TV2 + Replay)
└── docs/                               # GDD, 4W1H, UML (.puml/.mmd + PNG/SVG), Test Plan, Bug Log, Checklist
```

---

## 3. Mô hình Tương tác Server-Authoritative: Player – Room – Match – Deck

```mermaid
sequenceDiagram
    actor A as Player A (Client)
    actor B as Player B (Client)
    participant Hub as SignalR Hub / REST API
    participant TV2 as Room & Matchmaking Service (TV2)
    participant TV1 as MatchSession & RuleEngine (TV1)
    participant DB as SQLite / JSON Storage

    A->>Hub: CreatePrivateRoom()
    Hub->>TV2: RoomManager.CreateRoom(PlayerA)
    TV2-->>A: RoomCreated(RoomId, RoomCode="K7M4P9", Status=Waiting)

    B->>Hub: JoinRoom(RoomCode="K7M4P9")
    Hub->>TV2: Validate(exists, notExpired, notFull, notSelf, notInMatch)
    TV2-->>A: RoomUpdated(Status=Ready, Players=[A, B])
    TV2-->>B: RoomUpdated(Status=Ready, Players=[A, B])

    A->>Hub: SetReady(true)
    B->>Hub: SetReady(true)
    TV2->>TV2: DeckValidator.VerifyStandardDeck(40 Main + 20 Extra)
    TV2->>TV2: DeckShuffler.ShuffleIndependent(A), ShuffleIndependent(B)
    TV2->>TV1: CreateMatchSession(MatchId, StandardDeckA, StandardDeckB, FirstPlayer)
    TV1-->>A: MatchSnapshot(Version=1, MyHand=5, OppHandCount=5, LP=4000, Timer=60s)
    TV1-->>B: MatchSnapshot(Version=1, MyHand=5, OppHandCount=5, LP=4000, Timer=60s)

    A->>Hub: SubmitAction(ActionId=GUID, SynthesizeCommand)
    Hub->>TV1: IdempotencyCheck(ActionId) → TurnStateGuard → SynthesisResolver (Atomic)
    TV1->>DB: AppendActionLog & UpdateSnapshot(Version=2)
    TV1-->>A: StateDelta(Version=2)
    TV1-->>B: StateDelta(Version=2, MaskedPrivateInfo)
```

### Bảo mật & Chống gian lận Luồng đấu
1. **Tách định danh:** `PlayerId` (GUID tài khoản) ≠ `ConnectionId` (SignalR tạm) ≠ `RoomId` (GUID nội bộ) ≠ `RoomCode` (6 ký tự bỏ `O/0/I/1`) ≠ `MatchId` (GUID trận) ≠ `CardInstanceId` (GUID từng bản sao lá bài).
2. **Idempotency & Sequence:** Mọi lệnh gửi kèm `ActionId` chống lặp khi mạng retry; mọi snapshot mang `Version` tăng đơn điệu để client phát hiện gói cũ và tự gọi `ResyncMatch(matchId)`.
3. **Ẩn thông tin bí mật:** Client chỉ nhận bài tay của chính mình, số lượng bài tay/deck đối thủ, bài úp bị che, và **không bao giờ nhận `CorrectOption` của câu hỏi Thử Thách** trước khi server khóa & chấm đáp án.
4. **Pause trong trận Online vs AI:** Trận AI cho phép tạm dừng đồng hồ; trận Online 1v1 nút Pause chỉ mở overlay Cài đặt/Luật chơi, **tuyệt đối không dừng đồng hồ server**.
5. **Replay / Rematch sạch:** Khởi tạo `MatchId` mới, `CardInstanceId` mới, bộ `ActionId` mới, `TurnManager` và timer mới, hủy đăng ký Observer cũ để không rò rỉ trạng thái của cả TV1 và TV2.

---

## 4. Mô hình Dữ liệu (SQLite + EF Core & JSON Ngoài)

### 4.1. Lưu trữ bền vững SQLite (EF Core — ẩn sau Repository Interface)
- `PlayerAccounts` (`PlayerId` PK, `Username` UK, `PasswordHash`, `CreatedAt`, `LastSeenAt`, `PresenceStatus`)
- `PlayerProfiles` (`PlayerId` PK/FK, `DisplayName`, `AvatarKey`, `AudioSettingsJson`, `UiSettingsJson`)
- `PlayerRanks` (`PlayerId` PK/FK, `Rating`, `RankTier`, `UpdatedAt`) — *chỉ dùng ghép trận & thành tích*
- `PlayerStats` (`PlayerId` PK/FK, `MatchesPlayed`, `Wins`, `Losses`, `Draws`, `ChallengesCorrect`, `ChallengesTotal`)
- `MatchHistoryEntries` (`MatchId` PK, `RoomId`, `Mode`, `Player1Id`, `Player2Id`, `WinnerPlayerId`, `WinReason`, `FinalLpP1`, `FinalLpP2`, `TotalTurns`, `StartedAt`, `EndedAt`, `ActionLogJson`)
- `SavedMatchRecords` (`SaveId` PK, `OwnerPlayerId` FK, `SaveName`, `SchemaVersion`, `Mode`, `TurnNumber`, `FilePath`, `SavedAt`)

### 4.2. Tệp dữ liệu ngoài JSON (`data/`, có `schemaVersion`, kiểm định lúc khởi động)
- `data/cards.json`: Toàn bộ định nghĩa thẻ từ `Danh sách thẻ V2` (ánh xạ `CardCode` ổn định `HC22-Mxxx`/`HC22-Xxxx` + `SourceCardId`, không dùng tên làm khóa chính).
- `data/standard_deck_v2_2.json`: Chính xác 40 Main Deck + 20 Extra Deck từ sheet `Bộ bài chuẩn 1v1`.
- `data/questions_v2_2.json`: Ngân hàng câu hỏi từ `Ngân hàng câu hỏi` (khóa ổn định `QuestionCode` gắn trực tiếp vào `ChallengeCard`).
- `data/rules_v2_2.json` & `data/balance_config.json`: Toàn bộ tham số LP (4000/5000), thời gian (1800s/60s/20s), giới hạn (3 ô sân, 1 ô Phép/Bẫy, 1 Thử thách/lượt, 3/trận), room TTL, reconnect grace, ngưỡng matchmaking MMR.

---

## 5. Danh mục ≥ 24 Lớp UML Thực chất (Đủ 6 Quan hệ UML)

*(Loại trừ hoàn toàn Program, DTO rỗng, Enum ≤2 giá trị; mọi lớp đều có trạng thái/bất biến và hành vi thực chất)*

| Phân hệ | Nhóm lớp | Các lớp thực chất trong UML Tổng (26 lớp) |
|---|---|---|
| **TV1 (13 lớp)** | Card Hierarchy & Match Core | `CardDefinition` *(abstract)*, `ElementCard`, `CompoundCard`, `SpellCard`, `TrapCard`, `BalanceCard`, `ChallengeCard`, `CardInstance`, `DuelBoard`, `FieldSlot`, `LifePointManager`, `TurnManager`, `MatchSession` |
| **TV1 (Rules & Patterns)** | Engine, Resolvers & State/Command | `RuleEngine`, `SynthesisResolver`, `CombatResolver`, `EffectResolver`, `QuestionResolver`, `ITurnPhaseState` (`DrawPhaseState`, `ActionPhaseState`, `BattlePhaseState`, `ChallengePendingState`), `IGameCommand` (`PlayCardCommand`, `SynthesizeCommand`, `AttackCommand`, `ChangePositionCommand`, `AnswerChallengeCommand`, `EndTurnCommand`) |
| **TV2 (13 lớp)** | Player, Room, Matchmaking, Deck, AI & Persistence | `PlayerAccount`, `PlayerProfile`, `PlayerRank`, `PlayerStats`, `MatchRoom`, `RoomCode`, `MatchmakingQueue`, `MatchmakingEngine`, `DeckDefinition`, `DeckValidator`, `DeckShuffler`, `CardFactory`, `EasyAiStrategy`, `HardAiStrategy`, `MatchEventPublisher`, `JsonMatchSaveStorage` |

**Ánh xạ đủ 6 quan hệ UML:**
1. **Inheritance (`<|--`):** `CardDefinition` ← `ElementCard`, `CompoundCard`, `SpellCard`, `TrapCard`, `BalanceCard`, `ChallengeCard`.
2. **Realization (`<|..`):** `IAiStrategy` ← `EasyAiStrategy`/`HardAiStrategy`; `ITurnPhaseState` ← các Concrete Phase States; `ICardEffectHandler` ← các Concrete Effect Handlers; `ISaveStorage` ← `JsonMatchSaveStorage`.
3. **Composition (`*--`):** `MatchSession` tạo & sở hữu vòng đời 2 `PlayerMatchState` + `TurnManager`; `DuelBoard` tạo nội bộ 3 `FieldSlot` (hủy bàn đấu → hủy ô sân); `PlayerAccount` sở hữu `PlayerProfile`/`PlayerRank`/`PlayerStats`.
4. **Aggregation (`o--`):** `MatchEventPublisher` giữ tập `IMatchObserver` đăng ký từ bên ngoài; `MatchRoom` giữ tham chiếu 1–2 `PlayerAccount`; `DeckDefinition` gom các `DeckEntry` trỏ tới `CardDefinition`.
5. **Association (`-->`):** `CardInstance` tham chiếu 1 `CardDefinition`; `RuleEngine` liên kết tới `CombatResolver`, `SynthesisResolver`, `EffectResolver`, `QuestionResolver`.
6. **Dependency (`..>`):** `RuleEngine.Execute(MatchSession, IGameCommand)` nhận Command qua tham số; `DeckShuffler.Shuffle(List<CardInstance>, IRandomProvider)` phụ thuộc tạm thời `IRandomProvider`.

**≥ 4 Sơ đồ Hành vi Động sẽ xuất `.puml`/`.mmd` + PNG/SVG ở Giai đoạn B:**
1. *(TV1)* State Machine Diagram: Vòng đời Pha lượt (`Draw → Action ↔ ChallengePending → Battle → EndTurn / Finished`) kèm Guard cấm đánh ngoài lượt/sai pha.
2. *(TV1)* Sequence Diagram: Luồng Tổng hợp Hợp chất nguyên tử (Atomic Synthesis + Cân Bằng `CB-∞` + nhánh lỗi thiếu nguyên tố/timeout hoàn nguyên).
3. *(TV2)* State Machine Diagram: Vòng đời Phòng đấu (`Waiting → Ready → Playing → Completed / Expired`) kèm Guard chặn phòng đầy/mã hết hạn.
4. *(TV2 & Xuyên TV1↔TV2)* Sequence Diagram: Luồng Tạo phòng → Join mã → Ready → Shuffle độc lập (TV2) → Khởi tạo `MatchSession` & Đánh lượt đầu + Phát sự kiện `IGameEventPublisher` cập nhật HUD/History (TV1↔TV2).

---

## 6. Thiết kế 4 Thuật toán Cốt lõi (≥ 2/TV) + AI Strategy

| STT | Thuật toán & Lớp chịu trách nhiệm | Phụ trách | Độ phức tạp | Trường hợp biên bắt buộc kiểm thử |
|---:|---|---|---|---|
| **1** | **`SynthesisResolver`** (Phân tích công thức Unicode có ngoặc, phân loại Đơn giản/Phức tạp, kiểm tra nguyên tố + `CB-∞`, thanh toán nguyên tử) | **TV1** | Thời gian `O(|F| + |M|)`, Bộ nhớ `O(|E|)` | Công thức có ngoặc `Ca(OH)₂`; thiếu hẳn 1 nguyên tố dù có `CB-∞`; dùng `CB-∞` cho hợp chất đơn giản; công thức ngoài Extra Deck; hủy/timeout hoàn nguyên không trừ bài một phần; hết bản sao trong Extra Deck. |
| **2** | **`CombatResolver`** (Kiểm tra lượt/pha/mục tiêu, ATK-vs-ATK, ATK-vs-DEF, tấn công trực tiếp, bộ đếm hiệu ứng không cộng dồn, kiểm tra thắng/thua ngay) | **TV1** | Thời gian `O(S + M)` (`S` số ô sân ≤ 6, `M` số hiệu ứng đang hoạt động) | Tấn công ở pha cấm; đổi thế sau khi đánh; `ATK == ATK` (hòa hủy cả 2, 0 LP); `ATK < DEF` (phản sát thương); ngoại lệ `Natri` gặp `H₂O`; sát thương vượt LP kẹp biên `0` kết thúc trận ngay. |
| **3** | **`DeckShuffler`** (Fisher–Yates Shuffle phía server với `IRandomProvider` tiêm qua DI) | **TV2** | Thời gian `O(N)`, Bộ nhớ phụ `O(1)` (`N = 40`) | Bộ bài rỗng / 1 lá; đảm bảo bảo toàn đúng 40 bản sao không mất/nhân bản lá; 2 người nhận 2 hoán vị độc lập từ cùng bộ chuẩn; xác định 100% khi tiêm `SeededRandomProvider` trong Unit Test. |
| **4** | **`MatchmakingEngine`** (Ghép cặp theo hàng đợi ưu tiên Rating + mở rộng biên độ theo thời gian chờ `delta = base + step * floor(wait/interval)`) | **TV2** | Thời gian `O(Q log Q)` theo kích thước hàng đợi `Q` | Hàng đợi rỗng / chỉ 1 người; 2 người lệch rating vượt ngưỡng nhưng dần hội tụ theo thời gian chờ; người chơi hủy tìm đồng thời lúc đang ghép (race condition); chặn 1 tài khoản vào 2 ticket trùng. |
| *(Mở rộng)* | **`EasyAiStrategy` & `HardAiStrategy`** (AI chọn nước đi hợp lệ không gian lận; Hard chấm điểm bàn đấu heuristic có giới hạn độ sâu/thời gian, chạy async) | **TV2** (gọi hợp đồng TV1) | Easy `O(A)`, Hard `O(A · D)` giới hạn `< 50ms` | AI không đọc bài tay/bài úp/đáp án đúng của người chơi; không treo UI; không đi nước trái luật khi sân đầy hoặc hết bài. |

---

## 7. Kế hoạch GoF Design Patterns (5 Mẫu thuộc 2 Nhóm — TV1, TV2 & Cầu nối)

| Mẫu GoF | Nhóm | Chủ sở hữu | Vai trò GoF trong Code | Đánh đổi / Nhược điểm (chuẩn bị phản biện W) |
|---|---|---|---|---|
| **Factory Method** (`ICardFactory`, `CardFactory`, `EffectHandlerFactory`) | Creational | **TV2** (cấp thẻ cho TV1) | Tạo đa hình 6 lớp con thẻ & effect handler từ JSON mà không viết `switch-case` khổng lồ. | Tăng số lớp/bảng đăng ký; cần kiểm định ánh xạ mã thẻ lúc khởi động để tránh lỗi runtime. |
| **State** (`ITurnPhaseState`, `RoomState`) | Behavioral | **TV1** (Turn) & **TV2** (Room) | Loại bỏ chuỗi `if-else` lồng nhau kiểm tra pha; Guard chặn tuyệt đối hành động sai pha. | Tăng số lớp trạng thái nhỏ; phải kiểm soát rõ chuyển tiếp hợp lệ để không kẹt pha. |
| **Command** (`IGameCommand` & 6 Concrete Commands) | Behavioral | **TV1** | Đóng gói mọi hành động kèm `ActionId` chống trùng lặp, ghi nhật ký kiểm toán & xem lại trận. | Tăng chi phí tạo đối tượng command & tuần tự hóa log cho mỗi hành động. |
| **Strategy** (`IAiStrategy`, `ICardEffectHandler`) | Behavioral | **TV1** (Effect) & **TV2** (AI) | Hoán đổi độ khó AI Easy/Hard và mở rộng hiệu ứng thẻ mới theo OCP không sửa `RuleEngine`. | Caller/Factory phải biết cách chọn đúng Strategy; lạm dụng cho logic đơn giản gây phân mảnh code. |
| **Observer** (`IGameEventPublisher`, `IMatchObserver`) | Behavioral | **Cầu nối TV1 ↔ TV2** | Core (TV1) chỉ phát Domain Event (`LpChanged`, `TurnChanged`, `MatchEnded`); TV2 (SignalR HUD, History, Audio) lắng nghe không tạo phụ thuộc ngược. | Nguy cơ rò rỉ bộ nhớ / `NullReferenceException` nếu quên `Unsubscribe` khi kết thúc/Replay trận đấu. |

### Cây Ngoại lệ Riêng (`CustomException`)
`ChemistryGameException` (abstract) ← `InvalidCardDataException`, `InvalidDeckException`, `RoomNotFoundException`, `RoomStateException`, `MatchRuleViolationException`, `InsufficientSynthesisMaterialsException`, `SaveCorruptedException`, `UnauthorizedMatchActionException`. Tuyệt đối **0 `catch {}` rỗng**.
