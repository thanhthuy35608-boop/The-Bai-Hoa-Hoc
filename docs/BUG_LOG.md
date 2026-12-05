# NHẬT KÝ LỖI & KIỂM THỬ PLAYTEST CHÉO TV1 ↔ TV2 (`docs/BUG_LOG.md`)

Tài liệu ghi nhận **6 lỗi thực tế (3 TV1 + 3 TV2)** phát hiện trong quá trình xây dựng, tích hợp và kiểm thử chéo, đầy đủ **6 cột bắt buộc** theo tiêu chí `5.2` Checklist Nhóm 2 người, kèm bảng **16 ca Playtest chéo TV1 ↔ TV2**.

---

## 1. Bảng Nhật ký Lỗi (Bug Log — 6/6 Đã sửa & Khóa bằng Regression Test)

| Bug-ID | Mô tả & Bước tái hiện | Nguyên nhân gốc (Root Cause) | Cách sửa & Tệp mã nguồn | Regression Test ID | Phụ trách |
|---|---|---|---|---|---|
| **BUG-01** | **Tác động `Axit loãng` lên `Nhôm (Al)` không áp dụng giảm 200 LP khi kiểm thử chuỗi 2 lượt liên tiếp.**<br>1. P1 đánh `Axit loãng` lên `Al` của P2 ở Lượt 1.<br>2. Qua Lượt 3, P1 đánh lá `Axit loãng` thứ 2 lên `Al` nhưng P2 vẫn nhận đủ 300 sát thương. | Cờ `AluminumAcidReductionUsedThisTurn` (và `ZincAcidReflectUsedThisTurn`) chỉ được reset cho `nextPlayer` trong `StartNewTurnReset()`, không reset cho người phòng thủ khi chuyển sang lượt đối thủ mới. | Bổ sung `PlayerMatchState.ResetOpponentTurnDefenses()` và gọi tại `RuleEngine.FinishCurrentTurnAndAdvance()` cho người vừa kết thúc lượt. (`PlayerMatchState.cs`, `RuleEngine.cs`) | `UT_TV1_08` | **TV1** |
| **BUG-02** | **Ngoại lệ `Natri (Na)` bị chặn tấn công trực tiếp khi sân đối thủ chỉ còn duy nhất lá `Nước (H₂O)`.**<br>1. Đối thủ chỉ đặt `H₂O` trên sân.<br>2. P2 chọn `Natri` bấm Tấn công trực tiếp → bị từ chối với lỗi *"Đối thủ vẫn còn lá trên sân"*. | `CombatResolver.ResolveAttack` chỉ kiểm tra `opponentMonsters.Count > 0` mà chưa xét tổ hợp ngoại lệ `isSodium && opponentMonsters.All(m => m.Definition.SourceCardId == 26)`. | Cập nhật nhánh Direct Attack trong `CombatResolver.cs` cho phép `Natri` tấn công trực tiếp (+300 LP bonus) khi đối thủ trống sân hoặc chỉ có `H₂O`, đồng thời giữ cấm chọn `H₂O` làm mục tiêu. | `UT_TV1_07` | **TV1** |
| **BUG-03** | **Gửi trùng gói lệnh `EndTurn` do người chơi bấm đúp hoặc retry mạng làm nhảy liền 2 lượt.**<br>1. Client gửi `POST /api/matches/{id}/commands` với cùng `ActionId` 2 lần liên tiếp.<br>2. Nếu không khóa idempotency, lượt nhảy từ 1 → 3 và AI đi hai lần. | Ban đầu `MatchSession` chưa lưu tập `ProcessedActionIds` trước khi thực thi `IGameCommand`. | Thêm `HashSet<Guid> _processedActionIds` vào `MatchSession.cs` + kiểm tra `HasProcessedAction(command.ActionId)` ngay đầu `RuleEngine.ExecuteCommand()`. | `UT_TV1_14`, `IT_10` | **TV1** |
| **BUG-04** | **`WebApplicationFactory` Integration Test không áp dụng `ConnectionStrings` & `Jwt:Secret` ghi đè từ bộ nhớ test.**<br>1. Chạy `FullStackIntegrationTests` ghi đè SQLite sang thư mục tạm.<br>2. Nếu đọc `builder.Configuration[...]` trực tiếp ngoài lambda DI, app vẫn trỏ về file DB production. | Cấu hình EF Core và `JwtBearerOptions` bị đọc sớm (eager) tại thời điểm khởi tạo `WebApplicationBuilder` trước khi `ConfigureAppConfiguration` của test chạy. | Chuyển sang đọc lazy qua `sp.GetRequiredService<IConfiguration>()` trong `AddDbContextFactory` và `AddOptions<JwtBearerOptions>.Configure<IConfiguration>` tại `Program.cs`. | `IT_02`, `IT_06` | **TV2** |
| **BUG-05** | **Nạp tệp Save JSON bị sửa hỏng hoặc sai `schemaVersion` gây lỗi HTTP 500 thay vì thông báo lịch sự HTTP 422.**<br>1. Ghi dữ liệu JSON cụt dấu ngoặc hoặc `"schemaVersion": "9.9.9"` vào `saves/`.<br>2. Gọi `LoadFromFilePathAsync` → ném `JsonException` không được bao bọc. | `JsonMatchSaveStorage` thiếu kiểm định `schemaVersion == "2.2.0"`, kiểm tra `Player1/Player2 != null` và bắt riêng `JsonException`/`IOException` chuyển sang `SaveCorruptedException`. | Chuẩn hóa kiểm định schema trong `JsonMatchSaveStorage.LoadFromFilePathAsync()` và ánh xạ `SaveCorruptedException` → HTTP `422` trong `GlobalExceptionMiddleware.cs`. | `IT_07` | **TV2** |
| **BUG-06** | **Phòng riêng vẫn cho phép người chơi thứ 3 hoặc chính chủ phòng join trùng khi không kiểm tra đồng thời `RoomStatus` & `ExpiresAtUtc`.**<br>1. Chủ phòng tạo phòng → gọi lại `/api/rooms/{code}/join` bằng chính tài khoản mình hoặc gọi sau khi phòng hết TTL 15 phút. | `MatchRoom.Join` chưa gọi `CheckExpiration(utcNow)` trước khi kiểm tra trạng thái và chưa chặn `Participants.Any(p => p.PlayerId == player.PlayerId)`. | Bổ sung Guard đầy đủ trong `MatchRoom.Join()` & `SetReady()` tại `RoomDomain.cs` (kiểm tra TTL → trạng thái → trùng người → sức chứa tối đa 2). | `UT_TV2_05`, `IT_03` | **TV2** |

---

## 2. Biên bản Kiểm thử Playtest Chéo TV1 ↔ TV2 (16 Ca Kiểm thử — Đạt ≥ 15 ca)

| Ca # | Người test | Phân hệ được test | Kịch bản kiểm thử thực tế | Kết quả |
|---:|---|---|---|---|
| PT-01 | TV1 | TV2 Auth/Profile | Đăng ký mới → đăng nhập sai mật khẩu (chặn) → đăng nhập đúng → đổi tên & avatar → F5 giữ nguyên | PASS |
| PT-02 | TV1 | TV2 Audio Persist | Tắt BGM, đặt SFX = 0.85 → tải lại trang (F5) & đăng xuất/đăng nhập lại → giữ nguyên thông số | PASS |
| PT-03 | TV1 | TV2 Private Room | Tài khoản A tạo phòng 6 ký tự (0 có O/0/I/1) → Tài khoản B nhập mã sai (404) → nhập mã đúng → vào Lobby | PASS |
| PT-04 | TV1 | TV2 Room Ready & Leave | Chủ phòng rời phòng khi có 2 người → quyền chủ phòng chuyển cho B, trạng thái về `Waiting`, hủy Ready | PASS |
| PT-05 | TV1 | TV2 Quick Match | A & B cùng bấm Đấu nhanh → tự ghép cặp vào trận 1v1, bài tay đối thủ ẩn `HIDDEN` | PASS |
| PT-06 | TV1 | TV2 Catalog 104 thẻ | Mở `/decks`: kiểm tra đủ 40 Main chuẩn, 20 Extra chuẩn, 13 Dự phòng, 56 Hợp chất mở rộng, 11 chủ đề THCS | PASS |
| PT-07 | TV1 | TV2 Save/Load JSON | Đánh 2 lượt trận AI → bấm Lưu JSON → về `/practice` tải lại → khớp 100% LP, sân, tay, Mộ, lượt | PASS |
| PT-08 | TV1 | TV2 AI Easy vs Hard | Chơi 5 lượt với AI Easy và 5 lượt với AI Hard → AI Hard ưu tiên tổng hợp & dùng phép hợp lý, phản hồi `< 50ms` | PASS |
| PT-09 | TV2 | TV1 Đặt Nguyên tố & Đổi thế | Đặt 1 Nguyên tố ở Lượt 1 → thử đặt lá thứ 2 (bị chặn) → đổi thế Công/Thủ → thử đổi lần 2 (bị chặn) | PASS |
| PT-10 | TV2 | TV1 Combo Đơn giản (`H₂O`, `NaCl`) | Tổng hợp `H + O → H₂O` không dùng `CB-∞`; tổng hợp `Na + Cl → NaCl` tự động rút thêm 1 lá Main Deck | PASS |
| PT-11 | TV2 | TV1 Combo Nhiệt (`Đun nóng + MgO`) | Thử tổng hợp `MgO` khi chưa bật `Đun nóng` (bị chặn) → bật `t°` → tổng hợp `MgO` thành công (+200 DEF) | PASS |
| PT-12 | TV2 | TV1 Combo Phức tạp (`CB-∞` + Atomic) | Tổng hợp `Fe₂O₃` thiếu `CB-∞` (bị chặn, 0 lá mất) → đủ `Fe + O + CB-∞` → thành công, `CB-∞` vào Mộ | PASS |
| PT-13 | TV2 | TV1 Chiến đấu ATK/DEF & `Natri` | Đánh Lượt 1 (bị chặn); Lượt 2 đánh ATK>DEF xuyên sát thương; `Natri` bỏ qua `H₂O` đánh trực tiếp +300 LP | PASS |
| PT-14 | TV2 | TV1 Thử Thách 20s & Trần 5000 LP | Mở lá Thử Thách → đáp án xáo A/B/C/D (không lộ trong DevTools Network) → đúng +300 LP kẹp trần 5.000 | PASS |
| PT-15 | TV2 | TV1 Bẫy `Trung hòa` & `Axit loãng` | P2 úp `Trung hòa` + có `NaOH` → P1 dùng `Axit loãng` → bẫy tự lật hóa giải, 0 sát thương | PASS |
| PT-16 | TV1 & TV2 | Xuyên phân hệ Rematch & Lịch sử | Kết thúc trận → kiểm tra `/leaderboard` & `/history` có Replay Log → bấm **Đấu lại sạch** → MatchId mới, LP 4000, 0 state cũ | PASS |
