# KẾ HOẠCH KIỂM THỬ, MA TRẬN EP/BVA & KỊCH BẢN VẤN ĐÁP SỐNG (`docs/TEST_PLAN.md`)

## 1. Tổng quan Kiến trúc Kiểm thử (40 Automated Tests xUnit)

| Dự án kiểm thử | Số lượng | Phụ trách | Phạm vi & Đặc điểm |
|---|---:|---|---|
| `tests/ChemistryCardGame.Core.Tests` (`Tv1GameplayUnitTests`) | **14 Unit Tests** | **TV1** | Chạy Pure Headless `< 1s`, dùng **2 Fake/Stub phân hệ TV2** (`FakeDeckProvider`, `SpyMatchObserver`). |
| `tests/ChemistryCardGame.Core.Tests` (`Tv2DomainUnitTests`) | **12 Unit Tests** | **TV2** | Chạy Pure Headless `< 1s`, test `CardFactory`, `DeckValidator`, `DeckShuffler`, `MatchRoom`, `MatchmakingEngine`, `PlayerRank/Profile`, `Easy/HardAiStrategy`, `MatchEventPublisher`. |
| `tests/ChemistryCardGame.Application.Tests` (`ApplicationCrossModuleTests`) | **4 Cross-Module Mock Tests** | **TV1 (2) & TV2 (2)** | Mỗi TV mock/stub trực tiếp hợp đồng của phân hệ kia (`InMemoryPlayerRepo`, `InMemorySaveStorage`, `SpyNotifier`, `StubPasswordHasher`, `StubTokenGen`). |
| `tests/ChemistryCardGame.IntegrationTests` (`FullStackIntegrationTests`) | **10 Integration & Regression Tests** | **TV1 & TV2** | `WebApplicationFactory<Program>` + SQLite thật + `data/*.json` thật + `JsonMatchSaveStorage` thật (Save/Load Round-Trip, Corrupt JSON, 2-Player Room, Quick Match, AI Easy/Hard, Rematch sạch, Anti-cheat, Regression). |
| **TỔNG CỘNG** | **40 Tests** | **Cân bằng 50/50** | Vượt định mức Nhóm 2 người (≥ 18 Unit ≥ 9/TV, ≥ 8 Integration, ≥ 26 Tổng). |

## 2. Phân tích EP / BVA / State Transition áp dụng
- **Equivalence Partitioning (EP):** 6 loại thẻ (`Element`, `Compound`, `Spell`, `Trap`, `Balance`, `Challenge`); 2 nhóm hợp chất (Đơn giản vs Phức tạp); 2 nhóm kim loại cho `Axit loãng` (trước H `Mg/Al/Zn/Fe` vs sau H `Cu/Ag/Au`); trạng thái đúng/sai/timeout của câu hỏi 20s.
- **Boundary Value Analysis (BVA):** LP tại `0`, `4000`, `4850 + 300 → 5000` (clamped); Main Deck `39` vs `40` lá; Extra Deck `19` vs `20` lá; Số ô sân `3/3` khi tổng hợp; đồng hồ `20s` vs `21s` (challenge), `30:00` (match hard cap); Matchmaking `diff = 220` tại `t = 0s` (`range 100`) vs `t = 30s` (`range 250`).
- **State Transition Testing:**
  - `TurnPhase`: `Action → ChallengePending` (chặn `PlayElement`) → `Action` → `Battle` (chặn `ChangePosition` sau khi tấn công) → `Finished`.
  - `MatchRoom`: `Waiting → Ready → Playing → Completed`, nhánh ngoại lệ `Expired` và `Leave` chuyển quyền chủ phòng.

## 3. Kịch bản Thực hành Live Fault-Injection & Live OCP (Chuẩn bị Vấn đáp Mục 4.6 & 5.3)
1. **Live Fault-Injection (TV1):** Trong `LifePointManager.Heal`, tạm bỏ `Math.Min(MaxLp, ...)` → chạy `dotnet test --filter UT_TV1_10` → FAIL ngay (`Expected 5000, Actual 5150`) → đặt Breakpoint chỉ Root Cause → sửa lại PASS xanh.
2. **Live Fault-Injection (TV2):** Trong `MatchRoom.Join`, tạm đổi `_participants.Count >= 2` thành `> 2` → chạy `dotnet test --filter UT_TV2_05` → FAIL ngay (lọt người thứ 3) → Debug Call Stack → sửa PASS xanh.
3. **Live OCP (TV1):** Tạo lớp mới `ICardEffectHandler` và truyền vào `EffectResolver` (đã minh chứng tự động bởi `UT_TV1_13`, 0 sửa `RuleEngine`).
4. **Live OCP (TV2):** Tạo lớp mới `DefensiveAiStrategy : IAiStrategy` và đăng ký qua `IAiStrategyFactory.Register("Defensive", ...)` tại Composition Root (0 sửa `MatchOrchestratorService`).
