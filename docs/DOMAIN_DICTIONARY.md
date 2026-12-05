# TỪ ĐIỂN MIỀN & BẤT BIẾN OOP (`docs/DOMAIN_DICTIONARY.md`)

Tài liệu thống nhất toàn bộ **26 lớp thực chất** thuộc Core & Application (không tính `Program`, DTO rỗng hay enum 2 giá trị), bảo đảm 0 trùng lặp định nghĩa giữa TV1 và TV2.

| STT | Lớp / Interface | Phụ trách | Vai trò & Hành vi chính | Bất biến (Invariants) & Quan hệ UML |
|---:|---|---|---|---|
| 1 | `CardDefinition` *(abstract)* | TV1 | Lớp gốc đa hình định nghĩa 6 hành vi ảo (`CanOccupyMonsterSlot`, `CanBeSynthesisMaterial`, `IsBalanceWildcard`...) | `BaseAtk >= 0`, `BaseDef >= 0`, `CardCode` không rỗng (`<|--` gốc) |
| 2 | `ElementCard` | TV1 | Nguyên tố/đơn chất, xác định kim loại trước H (`Mg/Al/Zn/Fe`) & kim loại quý (`Cu/Ag/Au`) | Kế thừa `CardDefinition` (`<|--`) |
| 3 | `CompoundCard` | TV1 | Hợp chất Extra Deck gắn Value Object `SynthesisRecipe` | Bắt buộc có `Recipe` (`*-- SynthesisRecipe`) |
| 4 | `SpellCard` | TV1 | Bài phép kích hoạt ngay rồi vào Mộ | Kế thừa `CardDefinition` (`<|--`) |
| 5 | `TrapCard` | TV1 | Bài bẫy đặt úp tại ô Phép/Bẫy và kích hoạt phản ứng | Kế thừa `CardDefinition` (`<|--`) |
| 6 | `BalanceCard` | TV1 | Lá `CB-∞` bù không giới hạn chỉ số nguyên tử cho hợp chất phức tạp | `IsBalanceWildcard() == true` |
| 7 | `ChallengeCard` | TV1 | Lá Thử Thách mở modal câu hỏi 20s, gắn `LinkedQuestionCode` | Bắt buộc có `LinkedQuestionCode` |
| 8 | `CardInstance` | TV1 | Bản sao thực thi của 1 lá trong trận: Zone, Position, Modifiers không cộng dồn, lịch sử nguyên liệu `Điện phân` | Association `--> CardDefinition`; `EffectiveAtk/Def >= 0` |
| 9 | `LifePointManager` | TV1 | Quản lý LP với `ApplyDamage`, `Heal`, `Restore` | **Bất biến cứng:** `0 <= CurrentLp <= 5000` |
| 10 | `FieldSlot` & `DuelBoard` | TV1 | Sân đấu sở hữu cố định 3 `FieldSlot` + 1 ô `SpellTrapSlot` | **Composition `*--`:** hủy `DuelBoard` → hủy `FieldSlot` |
| 11 | `PlayerMatchState` | TV1 | Tổng hợp tay bài, deck, Mộ, Extra, bộ đếm lượt/trận, tính bonus ngữ cảnh (`Fe`, `CaCO₃`) | **Composition `*--`** `LifePointManager`, `DuelBoard` |
| 12 | `ITurnPhaseState` (+ 5 States) | TV1 | GoF **State Pattern**: `Draw`, `Action`, `ChallengePending`, `Battle`, `Finished` + Guard chặn sai pha | Realization `<|..` |
| 13 | `TurnManager` | TV1 | Đồng hồ trận 30p, đồng hồ lượt 60s, cơ chế Pause riêng cho chế độ AI | **Composition `*--`** trong `MatchSession` |
| 14 | `MatchSession` | TV1 | Aggregate Root 1 trận đấu: 2 `PlayerMatchState`, `TurnManager`, Idempotency `ActionId`, `ExportSaveState`/`RestoreFromSaveState` | Mask dữ liệu ẩn đối thủ trong `ToSnapshotFor` |
| 15 | `SynthesisResolver` | TV1 | Thuật toán #1: phân tích công thức Unicode/ngoặc, phân loại Đơn giản/Phức tạp, thanh toán nguyên tử | Lỗi/hủy → 0 lá bị trừ |
| 16 | `CombatResolver` | TV1 | Thuật toán #2: ATK/ATK, ATK/DEF, trực tiếp, ngoại lệ `Natri` vs `H₂O`, bonus `HCl` | Chặn Lượt 1, chặn đánh 2 lần, chặn lá bị `Kết tủa` |
| 17 | `EffectResolver` & `ICardEffectHandler` | TV1 | GoF **Strategy Pattern** (8 concrete handlers + `Register` mở rộng OCP không sửa `RuleEngine`) | Realization `<|..` |
| 18 | `QuestionResolver` | TV1 | Xáo A/B/C/D, ẩn đáp án đúng khỏi client, 20s timeout, khóa 1 lần trả lời, max 1/lượt & 3/trận | Trần hồi LP 5.000 |
| 19 | `IGameCommand` (+ 12 Commands) | TV1 | GoF **Command Pattern** gắn `ActionId` chống lặp và ghi nhật ký | Dependency `..>` trong `RuleEngine.ExecuteCommand` |
| 20 | `RuleEngine` | TV1 | Bộ máy luật trung tâm nối Commands, States, Resolvers và phát sự kiện qua `IGameEventPublisher` | 0 phụ thuộc Web/EF/SignalR |
| 21 | `CardFactory` (`ICardFactory`) | TV2 | GoF **Factory Method**: tạo đa hình 6 lớp con `CardDefinition` từ `cards.json` | Cung cấp lớp con cho TV1 (Cross-Module LSP) |
| 22 | `DeckDefinition`, `DeckValidator`, `DeckShuffler` | TV2 | Aggregation bộ bài + kiểm định 40/20 V2.2 + Thuật toán #3 Fisher–Yates `O(N)` | Bảo toàn 100% 40 bản sao; 2 người 2 hoán vị độc lập |
| 23 | `PlayerAccount`, `PlayerProfile`, `PlayerRank`, `PlayerStats` | TV2 | Hồ sơ người chơi, ELO Rating/Rank (không cộng chỉ số trận), cài đặt âm thanh bền vững | **Composition `*--`** trong `PlayerAccount` |
| 24 | `RoomCode` & `MatchRoom` | TV2 | Value Object 6 ký tự (bỏ `O/0/I/1`) + State Machine phòng `Waiting → Ready → Playing → Completed / Expired` | Chặn phòng đầy, tự join, quá hạn TTL |
| 25 | `MatchmakingEngine` | TV2 | Thuật toán #4: ghép cặp `O(Q log Q)` theo Rating + mở rộng biên theo thời gian chờ | Chống trùng ticket & hủy an toàn thread-safe |
| 26 | `IAiStrategy` (`EasyAiStrategy`, `HardAiStrategy`) & `MatchEventPublisher` | TV2 | GoF **Strategy** (AI không gian lận `< 50ms`) & GoF **Observer** (cầu nối TV1↔TV2, hỗ trợ `Unsubscribe`/`ClearSubscribers`) | Realization `<|..`, Aggregation `o-- IMatchObserver` |
