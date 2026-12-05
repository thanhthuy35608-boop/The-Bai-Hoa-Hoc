# KẾ HOẠCH CHỨC NĂNG & LỊCH TRÌNH TRIỂN KHAI (`docs/PLAN.md`)

**Dự án:** Web Game Hóa Học Chiến Thuật (V2.2 – Nhóm 02 người, MI4090)  
**Trạng thái hiện tại:** **Giai đoạn A – Hoàn tất Khảo sát & Lập kế hoạch (DỪNG CHỜ NGƯỜI DÙNG DUYỆT TRƯỚC KHI VIẾT MÃ).**

---

## 1. Tóm tắt Phạm vi Sản phẩm (V2.2 – Bộ bài chuẩn 1v1)

- **3 Chế độ chơi thực chất dùng chung 1 Core Rule Engine:**
  1. **Đấu nhanh Online 1v1 (Quick Match):** Hàng đợi `MatchmakingQueue` ghép theo Rating/Rank (chỉ dùng ghép trận & thành tích, không cộng chỉ số), tự nới biên theo thời gian chờ, chống ghép trùng.
  2. **Phòng riêng Online 1v1 (Private Room):** Tạo phòng sinh `RoomCode` 6 ký tự (bỏ `O/0/I/1`), chia sẻ mã, kiểm tra hợp lệ/hết hạn/phòng đầy, Ready 2 phía → tự khởi tạo trận SignalR thời gian thực.
  3. **Luyện tập đấu AI (Easy / Hard):** Dùng cùng bộ bài chuẩn 40 Main + 20 Extra và đúng luật V2.2; hai chiến lược `EasyAiStrategy` & `HardAiStrategy` không gian lận (không đọc dữ liệu ẩn/đáp án đúng của người chơi).
- **Đúng 100% luật V2.2:** 40 Main Deck (24 Nguyên tố, 5 Phép, 4 Bẫy, 3 Cân Bằng `CB-∞`, 4 Thử Thách) + 20 Extra Deck; xáo Main Deck độc lập ở server; 4.000 LP (tối đa 5.000 LP); 30 phút/trận, 60 giây/lượt, 20 giây/câu hỏi (+300 LP, tối đa 1/lượt & 3/trận); 3 ô Nguyên tố/Hợp chất + 1 ô Phép/Bẫy; Tổng hợp Hợp chất Đơn giản/Phức tạp thanh toán nguyên tử (atomic) & hoàn nguyên khi hủy/hết giờ; Chiến đấu ATK-ATK / ATK-DEF / trực tiếp; Lưu/Tải JSON 100% trạng thái; Lịch sử, BXH, BGM/SFX lưu bền vững & Replay/Rematch dọn sạch trạng thái 2 phân hệ.

---

## 2. Lịch trình 4 Tuần (Đảm bảo ≥ 24 Commits rải ≥ 3 Tuần & 11 Bước chuẩn)

| Tuần | Mốc triển khai (Vertical Slices) | Đầu ra kiểm chứng được (Build + Test + Docs) |
|---|---|---|
| **Tuần 1** | **Cổng duyệt GĐ A → Thiết lập nền tảng & Core Domain**<br>• Duyệt `OPEN_QUESTIONS.md` & cài Node.js LTS (nếu chốt React+TS+Vite).<br>• Xuất dữ liệu JSON có schema version từ Excel gốc (`data/*.json`) + bộ kiểm định schema lúc khởi động.<br>• Viết GDD, 4W1H, `GAME_RULES.md`, `DOMAIN_DICTIONARY.md`, `ALGORITHMS.md`, `UML/` (Class ≥20, Package, 4 State/Sequence).<br>• Dựng Solution `.NET 10` (`Core`, `Contracts`, `Application`, `Infrastructure`, `WebApi`, 3 Test projects) & `Client`. | Solution build 0 lỗi; `data/*.json` xác thực đúng 40+20 bộ chuẩn; hoàn tất tài liệu phân tích & bản vẽ UML nguồn `.puml` + PNG/SVG. |
| **Tuần 2** | **Lõi Pure OOP & Headless Unit Tests (TV1 & TV2 song song)**<br>• **TV1:** `CardDefinition` hierarchy, `DuelBoard`, `LifePointManager`, `TurnManager`, `SynthesisResolver`, `CombatResolver`, `EffectResolver`, `QuestionResolver`, State + Command + Effect Strategy, ≥12 Unit Tests + 2 Fake/Stub.<br>• **TV2:** `PlayerAccount/Profile/Rank/Stats`, `DeckValidator`, `DeckShuffler` (Fisher–Yates), `CardFactory`, `MatchRoom`/`RoomCode`, `MatchmakingEngine`, `Easy/HardAiStrategy`, `MatchEventPublisher` (Observer), ≥12 Unit Tests + 2 Fake/Stub. | **`Core.Tests` + `Application.Tests` ≥ 24 Unit Tests PASS 100% độc lập không cần UI/DB/SignalR**; kiểm toán 0 `using` hạ tầng trong `Core`. |
| **Tuần 3** | **Backend Authoritative, SQLite EF Core, SignalR & Frontend Figma**<br>• **TV2:** SQLite + EF Core repositories, JWT Auth + PBKDF2, `JsonMatchSaveStorage` (`ISaveStorage`), `LobbyHub` + REST APIs, React UI (Auth, MainMenu, Profile, QuickMatch, PrivateRoom, Lobby, DeckCatalog bám Figma `14:2`/`14:27`, CardDetail `14:48`, History/BXH, AudioManager BGM/SFX).<br>• **TV1:** `MatchCommandHandler`, `TurnTimeoutCoordinator`, `MatchHub` (ActionId idempotency, Snapshot Version, Reconnect), React UI (`MatchArenaPage` bám Figma `4:2`, `DuelBoardGrid`, `TacticalActionPad`, `SynthesisModal`, `ChallengeQuestionModal`, `MatchResultModal`). | Chạy thông suốt End-to-End 2 trình duyệt: Đăng nhập → Tạo phòng/Ghép nhanh → Ready → Đấu trọn ván 1v1 (đủ 4 combo chuẩn + Thử Thách 20s) → Lưu lịch sử & Rematch sạch. |
| **Tuần 4** | **Integration Tests, Playtest chéo, Bug Log & Clean-room Bàn giao**<br>• Viết ≥10 Integration/Regression Tests (Save/Load Round-Trip + Corrupt JSON, Cross-module TV1↔TV2, Replay sạch, Security/Anti-cheat).<br>• Thực hiện ≥15 ca Playtest chéo TV1↔TV2, ghi nhận & sửa ≥6 lỗi thực tế trong `docs/BUG_LOG.md` kèm Regression Tests.<br>• Thực hành Live Fault-Injection, Live OCP (mỗi TV tự thêm 1 biến thể mới) & đối chiếu 100% UML ↔ Code.<br>• Đóng gói Clean-room (≤3 phút), cập nhật `README.md`, `.env.example`, `checklist-mapping.md`, kịch bản Video Demo 3–5 phút. | **≥ 30 Automated Tests PASS 100%**, `git blame` logic 40%–60%, Clean-room build chạy sạch 0 lỗi, sẵn sàng vấn đáp A ↔ B. |

---

## 3. Chiến lược Kiểm soát Rủi ro Tiến độ & Chất lượng
1. **Rủi ro thiếu Node.js trên máy hiện tại (`OQ-03`):** Cần chốt ngay tại cổng duyệt GĐ A để cài đặt Node.js LTS một lần duy nhất trước khi khởi tạo `ChemistryCardGame.Client` (React + TS + Vite).
2. **Rủi ro xung đột 2 bản Excel (`OQ-02`) và 2 ô Phép trên Figma (`OQ-05`):** Không code đoán; đóng băng dữ liệu và cấu hình hóa trong `data/rules_v2_2.json` ngay sau khi nhóm duyệt `OPEN_QUESTIONS.md`.
3. **Rủi ro đồng bộ Realtime & Race Condition (Matchmaking / Double Click / Reconnect):** Áp dụng khóa theo `MatchId`/`RoomCode`, `ActionId` idempotency, `Version` snapshot tăng dần và kiểm thử tự động các kịch bản đồng thời.
4. **Rủi ro lệch UML ↔ Code hoặc lệch tỷ lệ Git TV1–TV2:** Sau mỗi lát dọc (Vertical Slice), cập nhật ngay UML, `checklist-mapping.md` và rà soát `git shortlog`/`git blame`.
