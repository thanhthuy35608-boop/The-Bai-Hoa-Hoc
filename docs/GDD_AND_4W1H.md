# GAME DESIGN DOCUMENT (GDD), 4W1H & CÂN BẰNG (`docs/GDD_AND_4W1H.md`)

## 1. Phân tích 4W1H
- **What (Sản phẩm là gì?):** **Hóa Học Chiến Thuật (V2.2)** — Web Game thẻ bài chiến thuật theo lượt 1v1 trực tuyến và luyện tập AI dành cho học sinh THCS, chuẩn hóa từ bộ thẻ Hóa học THCS V2.2 (**40 Main Deck + 20 Extra Deck** cố định giống nhau giữa 2 người chơi).
- **Who (Đối tượng sử dụng):** Học sinh THCS (lớp 8–9) ôn tập nguyên tố, công thức hóa học, dãy hoạt động kim loại, axit–bazơ–muối, phản ứng thế/nhiệt phân/điện phân; giáo viên dùng làm công cụ trực quan lớp học.
- **Why (Vì sao xây dựng?):** Kết hợp tư duy chiến thuật thẻ bài (tài nguyên, vị trí, tổng hợp, phản đòn bẫy) với kiến thức Hóa học THCS chính xác; loại bỏ yếu tố "pay-to-win" bằng bộ bài chuẩn cố định và cấp bậc chỉ dùng ghép trận/thành tích.
- **Where & When (Môi trường vận hành):** Ứng dụng Web đa trình duyệt (ASP.NET Core + SignalR + SQLite + React/TypeScript/Vite), chơi 1v1 online theo thời gian thực (15–25 phút/trận, giới hạn cứng 30 phút) hoặc luyện tập AI Easy/Hard kèm lưu/tải JSON.
- **How (Cách vận hành cốt lõi):** Kiến trúc **Server Authoritative + Pure C# OOP Core** tách biệt 100% khỏi UI/DB/SignalR. Mọi thao tác xáo bài Fisher–Yates, kiểm tra tổng hợp nguyên tử, đồng hồ 30p/60s/20s và chấm đáp án Thử Thách đều diễn ra trên máy chủ.

---

## 2. Game Loop & Turn Loop (Ánh xạ 1–1 vào `RuleEngine` & `TurnManager`)
1. **Khởi tạo (`RuleEngine.StartStandardMatch`):** Kiểm định `StandardDeckV2_2` (40+20) bằng `DeckValidator` → xáo độc lập Main Deck mỗi bên bằng `DeckShuffler` → mỗi người rút 5 lá → đặt `4.000 LP` (tối đa `5.000 LP`), đồng hồ trận `30:00`, đồng hồ lượt `60s` → chọn ngẫu nhiên người đi trước (bỏ qua bước rút ở Lượt 1).
2. **Vòng lặp lượt (`Draw → Action ↔ ChallengePending → Battle → End`):**
   - **Pha Rút (`Draw`):** Từ lượt 2 trở đi rút 1 lá đầu lượt. Hết Main Deck → kết thúc ngay (so LP, bằng thì hòa).
   - **Pha Hành động (`Action`):** Đặt tối đa 1 Nguyên tố (tối đa 3 ô sân); kích hoạt tối đa 1 Phép hoặc úp 1 Bẫy (tối đa 1 ô Phép/Bẫy); tổng hợp Hợp chất từ Extra Deck (thanh toán nguyên tử); đổi thế Công/Thủ tối đa 1 lần/lá trước khi đánh; kích hoạt tối đa 1 lá Thử Thách (tối đa 3/trận).
   - **Pha Thử Thách (`ChallengePending`):** Khóa thao tác khác; server xáo A/B/C/D (ẩn đáp án đúng); đồng hồ 20s nằm trong thời gian lượt; đúng `+300 LP` (trần `5.000 LP`), sai/hết giờ `0 LP` (không trừ LP).
   - **Pha Chiến đấu (`Battle`):** Từ lượt 2 trở đi; mỗi lá thế Công tấn công tối đa 1 lần (ATK-ATK, ATK-DEF, trực tiếp nếu sân địch trống hoặc ngoại lệ `Natri` gặp `H₂O`).
   - **Kết thúc lượt (`End`):** Hết 60s tự động chuyển lượt, giảm bộ đếm hiệu ứng 1 lượt.
3. **Điều kiện thắng/thua (`RuleEngine.CheckLifePointVictory` / `ProcessTimeouts`):**
   - `LP <= 0` → thua ngay lập tức.
   - Hết Main Deck khi cần rút → LP cao hơn thắng; bằng nhau thì hòa.
   - Hết 30 phút → LP cao hơn thắng; bằng LP so tổng ATK các lá trên sân; vẫn bằng thì hòa.

---

## 3. Bảng Cân bằng & 4 Combo Chuẩn (Dữ liệu hóa tại `data/rules_v2_2.json` & `data/balance_config.json`)

| Nhóm / Cơ chế | Thông số chuẩn V2.2 | Tệp cấu hình ngoài |
|---|---|---|
| Điểm gốc (LP) | Khởi đầu `4.000` · Trần `5.000` · Thua `0` | `rules_v2_2.json` |
| Thời gian | Trận `1.800s` (30p) · Lượt `60s` · Câu hỏi `20s` | `rules_v2_2.json` |
| Cơ cấu Bộ bài chuẩn | `40 Main` (`24` Nguyên tố + `5` Phép + `4` Bẫy + `3` CB-∞ + `4` Thử Thách) + `20 Extra` | `standard_deck_v2_2.json` |
| Sân đấu | `3` ô Nguyên tố/Hợp chất + `1` ô Phép/Bẫy (`OQ-05` đã chốt) | `rules_v2_2.json` |
| 4 Combo chuẩn thực chất | 1) `H + O → H₂O` (bảo vệ nhiệt)<br>2) `Na + Cl → NaCl` (+1 rút bài)<br>3) `Đun nóng (t°) + Mg + O → MgO` (+200 DEF)<br>4) `Axit loãng` ↔ `Bẫy Trung hòa + NaOH/Ca(OH)₂` (hoặc phản hồi `Zn` / giảm sát thương `Al`) | `EffectResolver.cs`, `SynthesisResolver.cs` |
| Ghép trận & Cấp bậc | Rating khởi đầu `1000`, `K=32`, biên độ `±100 MMR` nới `+50 / 10s` (tối đa `±600`), **không cộng ATK/DEF/LP** | `balance_config.json` |
| An toàn học đường THCS | Mọi phản ứng nguy hiểm (`Na + H₂O`, `Cl₂`, axit đặc) chỉ mô phỏng số; hiển thị cảnh báo cố định trên giao diện | `knowledge_reference.json`, `MatchArenaPage.tsx` |
