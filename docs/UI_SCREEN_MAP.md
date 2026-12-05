# BẢN ĐỒ MÀN HÌNH, WIREFRAME & USE CASE (`docs/UI_SCREEN_MAP.md`)

Tài liệu ánh xạ **1–1** giữa **15 Màn hình / Overlay**, **12 Use Cases** (chia đều TV1–TV2), **Route React**, **Component** và **Controller / SignalR Hub**, đáp ứng tiêu chí `1.1`, `2.1`, `3.1`, `4.2` của Checklist Nhóm 2 người.

---

## 1. Danh mục 12 Use Cases (6 TV1 + 6 TV2)

| Mã UC | Tên Use Case | Actor | Phụ trách | Tiền điều kiện | Luồng chính tóm tắt | Luồng ngoại lệ / Biên | Hậu điều kiện | Màn hình & Lớp xử lý |
|---|---|---|---|---|---|---|---|---|
| **UC-01** | Khởi tạo ván đấu & Xáo bài chuẩn | Hệ thống, Player A/B | **TV1 + TV2** | 2 người Ready (hoặc chọn AI) | TV2 kiểm tra deck 40+20 & xáo độc lập → TV1 tạo `MatchSession`, bốc 5 lá, chọn đi trước, đặt 4000 LP, đồng hồ 30p/60s | Deck sai cấu trúc → `InvalidDeckException`; 1 bên rớt mạng | Ván đấu vào `ActionPhase` lượt 1 | `MatchArenaPage` / `MatchSession` + `DeckShuffler` |
| **UC-02** | Đặt Nguyên tố & Đổi thế Công/Thủ | Player | **TV1** | Đang tới lượt & `ActionPhase` | Chọn lá Nguyên tố trên tay → Đặt Công/Thủ (≤1/lượt, ≤3 ô); Đổi thế ≤1 lần/lượt trước khi đánh | Quá 1 Nguyên tố/lượt, sân đầy 3 ô, đổi thế sau khi tấn công → Guard chặn | Bàn đấu & `Version` tăng, phát event HUD | `DuelBoardGrid` / `PlayCardCommand`, `ChangePositionCommand` |
| **UC-03** | Tổng hợp Hợp chất & Cân Bằng (`CB-∞`) | Player | **TV1** | `ActionPhase`, có công thức hợp lệ | Chọn công thức Extra Deck → Chọn nguyên liệu → Kiểm tra Đơn giản/Phức tạp (+1 `CB-∞`) → Xác nhận → Thanh toán nguyên tử | Thiếu nguyên tố, thiếu `CB-∞`, dùng `CB-∞` cho chất đơn giản, hủy/hết giờ → hoàn nguyên 100% | Hợp chất lên sân, ghi nhật ký nguyên liệu | `SynthesisModal` / `SynthesizeCommand`, `SynthesisResolver` |
| **UC-04** | Chiến đấu, Phép/Bẫy & Hiệu ứng | Player | **TV1** | `ActionPhase` (Phép/Bẫy) / `BattlePhase` (Tấn công) | Kích hoạt ≤1 Phép/Bẫy; chọn lá Công tấn công mục tiêu (ATK-ATK / ATK-DEF / trực tiếp), giải quyết bẫy & bộ đếm | Đánh ở pha sai, đánh 2 lần/lượt, đánh trực tiếp khi còn lá địch (trừ ngoại lệ), cộng dồn hiệu ứng cấm | Cập nhật LP, Mộ, hiệu ứng & kiểm tra LP=0 | `DuelBoardGrid` / `AttackCommand`, `CombatResolver`, `EffectResolver` |
| **UC-05** | Kích hoạt & Trả lời Thử Thách 20s | Player | **TV1** | `ActionPhase`, <1/lượt & <3/trận | Mở lá Thử Thách → Server xáo A/B/C/D (giấu đáp án) → Khóa chọn trong 20s → Chấm +300 LP (trần 5000) | Vượt giới hạn lượt/trận, hết 20s, gửi đáp án 2 lần → khóa trả 0 thưởng, không trừ LP | Lá vào Mộ, hiện giải thích THCS | `ChallengeQuestionModal` / `AnswerChallengeCommand`, `QuestionResolver` |
| **UC-06** | Kết thúc trận, Lưu/Tải & Replay/Rematch | Player, Hệ thống | **TV1 + TV2** | Trận đang chạy hoặc vừa kết thúc | Kiểm tra LP=0 / Deck-out / Hết 30p (so LP → tổng ATK → hòa); Save/Load JSON 100% snapshot; Rematch dọn sạch trạng thái | Tệp JSON Save hỏng/thiếu trường → `SaveCorruptedException` | Lưu `MatchHistory`, cập nhật Rating/Stats | `MatchResultModal`, `PauseOverlay` / `SaveLoadService` |
| **UC-07** | Đăng ký, Đăng nhập & Quản lý Hồ sơ | Guest, Player | **TV2** | Chưa/Đã đăng nhập | Đăng ký (PBKDF2 hash), Đăng nhập (JWT), cập nhật DisplayName/Avatar, xem Rank/Stats | Trùng Username, sai mật khẩu, token hết hạn | Phiên JWT hợp lệ, hồ sơ bền vững SQLite | `AuthPage`, `ProfilePage` / `AuthService`, `ProfileService` |
| **UC-08** | Đấu nhanh 1v1 (Matchmaking Queue) | Player | **TV2** | Đã đăng nhập, không ở trận khác | Vào hàng đợi → `MatchmakingEngine` ghép theo Rating & nới biên theo thời gian → Tạo phòng & chuyển Lobby | Hủy tìm, timeout, gửi 2 ticket trùng, rớt mạng | Ghép thành công 2 người vào `MatchRoom` | `MatchmakingPage` / `MatchmakingService`, `MatchmakingEngine` |
| **UC-09** | Tạo phòng riêng & Vào phòng bằng Mã | Player A, B | **TV2** | Đã đăng nhập | Tạo phòng sinh `RoomCode` 6 ký tự → Chia sẻ → Player B nhập mã → Chuyển `Ready` → Cả 2 xác nhận Sẵn sàng | Mã sai, hết hạn, phòng đầy, tự join phòng mình, chủ phòng rời | Chuyển sang `UC-01` khởi chạy trận 1v1 | `PrivateRoomPage`, `RoomLobbyPage` / `RoomService`, `LobbyHub` |
| **UC-10** | Xem Bộ bài chuẩn 1v1 & Thư viện thẻ | Player | **TV2** | Mở từ Main Menu | Xem danh sách 40 Main + 20 Extra cố định, lọc theo nhóm/chủ đề/công thức, xem chi tiết tách riêng Hiệu ứng & Kiến thức THCS | Dữ liệu lọc rỗng → hiện Empty State | Người chơi nắm rõ bộ chuẩn `StandardDeckV2_2` | `DeckCatalogPage`, `CardDetailModal` / `DeckCatalogService` |
| **UC-11** | Luyện tập với AI (Easy / Hard) | Player, AI | **TV2 + TV1** | Đã đăng nhập | Chọn AI Easy hoặc Hard → Khởi tạo trận chuẩn V2.2 → AI gọi `IAiStrategy` chọn lệnh hợp lệ không đọc dữ liệu ẩn | AI chạy async có giới hạn độ sâu, không treo UI | Hoàn thành ván tập, lưu lịch sử & cho Save/Load | `PracticeAiPage` → `MatchArenaPage` / `EasyAiStrategy`, `HardAiStrategy` |
| **UC-12** | Lịch sử trận, Bảng xếp hạng & Cài đặt | Player | **TV2** | Đã đăng nhập | Xem lịch sử trận & Replay Log từng lượt; xem BXH Rank/Rating; chỉnh BGM/SFX volume & lưu bền vững | Danh sách lịch sử trống; lỗi đồng bộ mạng | Lưu cấu hình âm thanh sau khi tắt mở app | `HistoryLeaderboardPage`, `SettingsModal` / `HistoryService`, `AudioService` |

---

## 2. Bản đồ 15 Màn hình / Overlay & Truy vết Figma

| STT | Màn hình / Overlay | Route React | Nguồn thiết kế | Use Case |
|---:|---|---|---|---|
| 1 | Đăng nhập / Đăng ký (`AuthPage`) | `/auth` | *Mở rộng từ Design System `4:2`/`14:2`* | `UC-07` |
| 2 | Trang chủ / Main Menu (`MainMenuPage`) | `/` | *Mở rộng từ Design System `4:2`/`14:2`* | `UC-07..12` |
| 3 | Hồ sơ người chơi / Rank / Thống kê (`ProfilePage`) | `/profile` | *Mở rộng từ Design System* | `UC-07` |
| 4 | Đấu nhanh / Matchmaking Queue (`MatchmakingPage`) | `/quick-match` | *Mở rộng từ Design System* | `UC-08` |
| 5 | Tạo phòng / Nhập mã phòng (`PrivateRoomPage`) | `/rooms` | *Mở rộng từ Design System* | `UC-09` |
| 6 | Lobby phòng & Ready State (`RoomLobbyPage`) | `/rooms/:code` | *Mở rộng từ Design System* | `UC-09` |
| 7 | Chọn Luyện tập AI Easy/Hard & Nạp Save (`PracticePage`) | `/practice` | *Mở rộng từ Design System* | `UC-11`, `UC-06` |
| 8 | Bộ bài chuẩn & Thư viện thẻ (`DeckCatalogPage`) | `/decks` | **Figma `14:2`, `14:27`, `84:2`, `84:20`** | `UC-10` |
| 9 | Chi tiết lá bài & Tra cứu kiến thức (`CardDetailModal`) | Modal overlay | **Figma `14:48`** | `UC-10` |
| 10 | Màn đấu bài 1v1 (`MatchArenaPage`) | `/match/:matchId` | **Figma `4:2`** | `UC-01..05` |
| 11 | Modal Tổng hợp Hợp chất (`SynthesisModal`) | Modal trên Arena | *Phong cách overlay `4:2`* | `UC-03` |
| 12 | Modal Câu hỏi Thử Thách 20s (`ChallengeQuestionModal`) | Modal trên Arena | *Phong cách Thử Thách `4:2`* | `UC-05` |
| 13 | Kết quả trận & Xem nhật ký (`MatchResultModal`) | Modal trên Arena | *Mở rộng từ Design System* | `UC-06` |
| 14 | Lịch sử trận & Bảng xếp hạng (`HistoryLeaderboardPage`) | `/leaderboard` | *Mở rộng từ Design System* | `UC-12` |
| 15 | Cài đặt âm thanh / Hướng dẫn / Pause Overlay (`SettingsPauseModal`) | Modal toàn cục | *Mở rộng từ Design System* | `UC-06`, `UC-12` |

---

## 3. Wireframe Sơ bộ cho các Màn mở rộng (Chưa có Frame trên Figma)

*(Tất cả đều dùng chung nền phòng thí nghiệm navy `#07152c`, khung kính `#101f39` viền cyan `#48c8fa`, font Inter và bảng màu 6 loại thẻ từ `4:2` & `14:2`)*

```text
[1. MAIN MENU (/)]
+------------------------------------------------------------------------+
| [⚛ HÓA HỌC CHIẾN THUẬT · V2.2]   [Hồ sơ/Rank] [🔊 Cài đặt] [Đăng xuất] |
+------------------------------------------------------------------------+
|  HERO LAB PANEL (nền 4:2 mờ)          |  3 CHẾ ĐỘ CHƠI CHÍNH           |
|  - Giới thiệu bộ chuẩn 40+20          |  [⚡ ĐẤU NHANH 1V1 (QUEUE)]     |
|  - Nhắc an toàn thí nghiệm THCS       |  [🔑 PHÒNG RIÊNG (MÃ PHÒNG)]   |
|                                       |  [🤖 LUYỆN TẬP AI (EASY/HARD)] |
|  [🃏 BỘ BÀI CHUẨN & THẺ] [🏆 XẾP HẠNG & LỊCH SỬ] [💾 TẢI TRẬN JSON]    |
+------------------------------------------------------------------------+

[2. PHÒNG RIÊNG & LOBBY (/rooms/:code)]
+------------------------------------------------------------------------+
|  PHÒNG ĐẤU 1V1 · BỘ CHUẨN V2.2         MÃ PHÒNG: [ K7M4P9 ] [📋 Sao chép]|
+------------------------------------+-----------------------------------+
|  NGƯỜI CHƠI 1 (Chủ phòng)          |  NGƯỜI CHƠI 2                     |
|  [Avatar] Tên · Hạng Đồng III      |  [Avatar] Tên · Hạng Đồng II      |
|  Bộ bài: StandardDeckV2_2 (40+20)  |  Bộ bài: StandardDeckV2_2 (40+20) |
|  Trạng thái: [✓ ĐÃ SẴN SÀNG]       |  Trạng thái: [⏳ CHƯA SẴN SÀNG]   |
+------------------------------------+-----------------------------------+
|  [✓ SẴN SÀNG / HỦY]                                      [⬅ RỜI PHÒNG] |
+------------------------------------------------------------------------+

[3. MODAL TỔNG HỢP HỢP CHẤT (ATOMIC 4 BƯỚC)]
+------------------------------------------------------------------------+
|  ⚗️ TỔNG HỢP HỢP CHẤT (EXTRA DECK: 20 LÁ)                        [×]   |
+------------------------------------+-----------------------------------+
|  1. Chọn Công thức (H₂O, Fe₂O₃...) |  2. Chọn nguyên liệu của bạn      |
|  - Đơn giản: H₂O (H + O)           |  [✓ H (Ô sân 1)] [✓ O (Trên tay)] |
|  - Phức tạp: Fe₂O₃ (Fe + O + CB-∞) |  [✓ Cân Bằng CB-∞ (Trên tay)]     |
|                                    |  3. Tổng chi phí hiến tế:         |
|  [Cảnh báo quy ước gameplay]       |  H + O + CB-∞ → Triệu hồi Fe₂O₃   |
+------------------------------------+-----------------------------------+
|  [Hủy (Hoàn nguyên 100%)]                    [✅ XÁC NHẬN TỔNG HỢP]    |
+------------------------------------------------------------------------+
```
