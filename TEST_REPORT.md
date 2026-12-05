# BÁO CÁO KIỂM THỬ — HÓA HỌC CHIẾN THUẬT (MIND DUEL V3)

**Ngày kiểm thử:** 2026-12-05  
**Môi trường:** Windows · .NET SDK 10.0.401 · Node.js v22.23.5 · Vite 6.4.6 · SQLite EF Core

---

## 1. Tổng quan Kết quả Build & Kiểm thử Tự động

| Hạng mục | Lệnh thực thi | Kết quả | Chi tiết |
| --- | --- | --- | --- |
| Backend Build | `dotnet build src/ChemistryCardGame.WebApi/ChemistryCardGame.WebApi.csproj` | **PASS** | 0 Error(s) (chỉ còn 4 cảnh báo NuGet NU1903 có sẵn từ baseline) |
| Frontend TypeScript + Vite Build | `npm.cmd run build` (`tsc --noEmit && vite build`) | **PASS** | 0 lỗi TS/build, xuất bundle vào `WebApi/wwwroot` trong 1.8s–2.7s |
| Unit Tests (`Core.Tests`) | `dotnet test ChemistryCardGame.sln` | **34 / 34 PASS** | 0 Failed, 0 Skipped |
| Application Mock Tests (`Application.Tests`) | `dotnet test ChemistryCardGame.sln` | **5 / 5 PASS** | 0 Failed, 0 Skipped |
| Full-Stack Integration Tests (`IntegrationTests`) | `dotnet test ChemistryCardGame.sln` | **14 / 14 PASS** | 0 Failed, 0 Skipped (SQLite thật, HTTP REST API, JSON round-trip) |
| **Tổng Automated Tests** | `dotnet test ChemistryCardGame.sln` | **53 / 53 PASS** | **100% PASS** |
| Kiểm thử trình duyệt E2E (`http://localhost:5090`) | Live Webview Browser Verification | **PASS (sau khi sửa 3 lỗi nhỏ)** | `0` console error, `0` page error, kiểm tra desktop `1280×800` & responsive `768×1024` |

---

## 2. Bảng đối chiếu chi tiết TC01 – TC30

| Mã TC | Kịch bản kiểm thử | Phương pháp kiểm chứng | Trạng thái | Bằng chứng / Ghi chú |
| --- | --- | --- | --- | --- |
| **TC01** | Sửa hồ sơ (tên hiển thị, vai trò, trường, lớp, năm sinh), lưu & kiểm tra lại sau tải lại trang | Automated (`UT_TV2_10`, `IT_11`) + Browser E2E | **PASS** | Đã cập nhật thành `Nhà Giả Kim E2E`, tải lại trang dữ liệu vẫn bền vững trong SQLite |
| **TC02** | Đổi avatar (preset + data URL tải ảnh) & kiểm tra tính riêng tư (Trường/Lớp/Năm sinh không lộ trên BXH) | Automated (`IT_11`) + Browser E2E | **PASS** | `/api/leaderboard` và trang `/xep-hang` hoàn toàn không chứa `THCS Kiểm Thử Bí Mật`, `8A1`, `2012` |
| **TC03** | Tạo bộ bài tùy chỉnh hợp lệ 40 lá (32 Nguyên tố + 5 Phép/CB-∞ + 3 Bẫy, 0 Hợp chất), lưu & chọn thi đấu | Automated (`UT_TV2_02`, `IT_12`) + Browser E2E | **PASS** | CRUD bộ bài lưu SQLite và kiểm định chính xác 32/5/3 |
| **TC04** | Chặn bộ bài sai số lượng / sai tỷ lệ / vượt giới hạn bản sao / chứa Hợp chất kèm lỗi cụ thể | Automated (`UT_TV2_02`, `IT_12`) + Browser E2E | **PASS** | Trả về HTTP 400 + danh sách lỗi chi tiết trên UI Deck Builder |
| **TC05** | Tay bài vượt 6 lá → vào `DiscardPending`, chặn hành động khác, gợi ý lá cũ nhất, bỏ đúng về 6 lá | Automated (`UT_TV1_20`) | **PASS** | Kiểm chứng chặn `EndTurn`, xác nhận `DiscardCard`, chuyển lại `Action` khi còn 6 lá |
| **TC06** | Đủ 5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy; từ chối khi đầy ô; không còn khu vực Extra Deck trên sân | Automated (`UT_TV1_17`, `IT_03`) + Browser E2E | **PASS** | DOM live xác nhận `.monster-slot = 10`, `.st-slot = 4`, Extra Deck pile = `0` |
| **TC07** | Quy tắc Công–Thủ: đặt Thủ mới úp, Công→Thủ giữ ngửa, Thủ→Công lật ngửa, ATK >/< /== DEF | Automated (`UT_TV1_06`, `UT_TV1_16`) | **PASS** | Đầy đủ cả 3 trường hợp so sánh chỉ số & trạng thái `IsFaceDown` |
| **TC08** | Tổng hợp chọn nguyên liệu trước hợp lệ (`H + O → H₂O`) không cần `CB-∞`, trừ đúng nguyên liệu | Automated (`UT_TV1_02`) | **PASS** | Đã kiểm chứng nguyên liệu vào Mộ và hợp chất ra sân |
| **TC09** | Chọn nguyên liệu sai / thiếu điều kiện (`Đun nóng`, `CB-∞`, đầy 5/5 ô) → báo rõ lý do, không mất bài | Automated (`UT_TV1_02`, `UT_TV1_03`, `UT_TV1_04`) | **PASS** | Rollback nguyên tử (0 lá bị mất sau lỗi) |
| **TC10** | Nhiều hợp chất hợp lệ từ cùng nguyên liệu (`Fe + O → FeO & Fe₂O₃`; `Fe + O + CB-∞ → Fe₃O₄`) | Automated (`UT_TV1_03`) | **PASS** | `EvaluateMaterials` trả về cả `FeO` và `Fe₂O₃` trong `ValidMatches`, `Fe₃O₄` trong `BlockedMatches` khi thiếu `CB-∞` |
| **TC11** | Không cho dùng `CB-∞` thay thế nguyên tố còn thiếu hoặc dùng `CB-∞` cho chất đơn giản | Automated (`UT_TV1_02`, `UT_TV1_03`) | **PASS** | Ném `InsufficientSynthesisMaterialsException` |
| **TC12** | 188 Hợp chất khởi đầu ở trạng thái khóa, ẩn hoàn toàn Tên/Công thức/Ảnh/Chỉ số/Kiến thức | Automated (`AT_NEW_01`, `IT_13`) + Browser E2E | **PASS** | API trả `Card = null`, UI hiển thị `0 / 188` thẻ khóa chỉ có `CardCode` & `STT` |
| **TC13** | Tổng hợp thành công lần đầu mở khóa vĩnh viễn hợp chất, tăng tiến độ & không tự thêm vào bộ bài 40 lá | Automated (`AT_NEW_01`) | **PASS** | Lần 1 trả `isFirst = true`, lần 2 `isFirst = false` & `SynthesisCount = 2` |
| **TC14** | Dữ liệu mở khóa lưu bền vững theo tài khoản sau khi đăng xuất/đăng nhập lại | Automated (`IT_13` + EF Core `PlayerUnlockedCards`) | **Hoàn thành (đã kiểm thử schema & repo)** | Đã kiểm tra bảng SQLite `PlayerUnlockedCards` và truy vấn theo `PlayerId`; chưa bấm tổng hợp trực tiếp đến mở khóa trong phiên trình duyệt |
| **TC15** | Chế độ AI Cơ bản bật gợi ý công thức trong khung Tổng hợp | Automated (`UT_TV1_21`, `IT_05`) + Browser E2E | **PASS** | Khung `💡 Gợi ý cho người mới` hiển thị đúng trong AI Cơ bản |
| **TC16** | Chế độ Thử thách AI & Đấu Online tắt hoàn toàn gợi ý tự động (`AvailableSyntheses` rỗng) | Automated (`UT_TV1_21`, `IT_03`, `IT_05`) | **PASS** | `AllowSynthesisHints == false` và `AvailableSyntheses` rỗng |
| **TC17** | Đấu 1v1 Online (Phòng riêng & Đấu nhanh), ẩn bài tay đối thủ, tùy chỉnh thời gian trận & lượt | Automated (`IT_03`, `IT_04`, `UT_TV2_05`) | **PASS** | Khớp cấu hình thời gian `1200s / 90s`, reset Ready khi chủ phòng đổi cấu hình |
| **TC18** | Quay lại trận đấu dang dở từ Trang chủ (`/api/matches/active` + banner "Quay lại trận đấu") | Automated (`IT_03`, `AT_TV2_02`) + Browser E2E | **PASS** | Rời bàn về Trang chủ thấy banner vàng, bấm quay lại đúng Turn 3 (`3.800 LP`) |
| **TC19** | Ẩn banner quay lại ngay sau khi trận đấu kết thúc | Automated (`IT_08`, `AT_TV1_02`) | **PASS** | `/api/matches/active` trả về HTTP `204 NoContent` sau khi đầu hàng |
| **TC20** | Hết thời gian lượt tự xử lý `DiscardPending` (bỏ lá cũ nhất) / `ChallengePending` và chuyển lượt | Automated (`UT_TV1_10`, `UT_TV1_20`) | **PASS** | Xử lý tự động không treo pha |
| **TC21** | Hiệu ứng Phép & Bẫy hoạt động đúng (Axit loãng, Điện phân, Đun nóng, Trung hòa...) & không gây lỗi | Automated (`UT_TV1_04`, `UT_TV1_08`, `UT_TV1_09`) | **PASS** | Đã phát `EffectVisualDto` đồng bộ với kết quả thực tế |
| **TC22** | Hệ thống phím tắt trong trận (`1–6`, `S`, `A`, `D`, `E`, `I`, `Enter`, `Esc`, `M`) | Browser E2E + Code Audit | **PASS (sau khi sửa phím `M`)** | Phím `1`, `I`, `S`, `Esc`, xác nhận `E` đều chạy chuẩn; lỗi toast phím `M` đã được sửa & build lại |
| **TC23** | BXH dùng dữ liệu thật 100%, Elo Online cập nhật đúng 1 lần/trận, AI không làm lệch Elo Online | Automated (`UT_TV2_09`, `IT_13`, `IT_14`) + Browser E2E | **PASS** | Trận AI giữ nguyên Elo `1000`; trận Online cộng/trừ Elo chính xác cho 2 phía |
| **TC24** | Điều khiển âm thanh Master / BGM / SFX bền vững sau khi tải lại trang | Automated (`UT_TV2_10`, `IT_02`) + Browser E2E | **PASS** | Lưu cả SQLite và `localStorage` |
| **TC25** | Banner thông báo giao chiến gọn, tự đóng và không chặn thao tác sân | Browser E2E + CSS Audit | **PASS** | Thanh trượt trên cùng `pointer-events: none` ở lớp bọc, tự đóng sau 2.4s |
| **TC26** | Đồng bộ đủ 224 thẻ, 188 hợp chất, 100 câu hỏi, phân loại chất cụ thể, tỷ lệ thẻ 5:8 đồng nhất | Automated (`IT_01`) + Browser E2E | **PASS** | Xác nhận 224 thẻ, 188 hợp chất, tỷ lệ thẻ `0.625` (`5:8`) chuẩn |
| **TC27** | Chống bấm đúp / gửi trùng lệnh bằng `actionId` idempotency | Automated (`UT_TV1_14`, `IT_10`) + Frontend `submittingRef` | **PASS** | Lần gửi trùng cùng `actionId` bị bỏ qua an toàn, không nhân đôi lượt hay lá bài |
| **TC28** | Giao diện responsive ở desktop `1280×800` và tablet/hẹp `768×1024` không tràn ngang hay chồng nút | Browser E2E + CSS Fix | **PASS** | Đã kiểm chứng chụp màn hình `768×1024` sạch đẹp; đã sửa sticky nav ở màn hình hẹp `≤ 980px` |
| **TC29** | Mở Hướng dẫn nhanh & Phím tắt ngay trong trận không làm mất trạng thái trận đấu | Browser E2E | **PASS** | Mở `📖 Luật` ngay trên bàn đấu giữ nguyên bài, LP và lượt |
| **TC30** | Chống gian lận (ngoài lượt / người ngoài phòng HTTP 403, ẩn đáp án `correctOption`, tệp lưu lỗi HTTP 422) | Automated (`IT_07`, `IT_09`, `IT_10`) | **PASS** | Mọi kịch bản bảo mật đều đạt |

---

## 3. Lỗi phát hiện trong kiểm thử trình duyệt & Đã khắc phục
1. **Phím tắt `M` trong trận đấu (`MatchArenaPage.tsx`):** `audioService.toggleMasterMute()` trả về object `AudioSettingsDto` nên điều kiện truthy luôn hiện thông báo "Đã tắt âm thanh" ở cả 2 lần bấm. **Đã sửa:** đọc `nextAudio.masterMuted` và đồng bộ gọi `api.updateAudio(nextAudio)`.
2. **Thanh điều hướng dính (`.top-nav`) ở màn hình siêu hẹp (`~606px`):** Khi link xuống 2–3 dòng, `position: sticky` hơi che phần đầu trang `/huong-dan`. **Đã sửa:** đặt `.top-nav { position: static; }` cho `@media (max-width: 980px)` trong `global.css`.
3. **Tiêu đề gợi ý trong `SynthesisModal.tsx`:** Khi cửa sổ hẹp, dòng tiêu đề gợi ý AI Cơ bản ép sát nút `Ẩn gợi ý`. **Đã sửa:** thêm `flexWrap: 'wrap'` và `gap: 10`.

---

## 4. Báo cáo Kiểm toán Dữ liệu Ảnh minh họa (131 thẻ đang chờ ảnh chính thức)
- **Tổng số thẻ chính thức từ Excel:** **224 thẻ** (36 Main Deck + 188 Extra Deck).
- **Đã gắn đúng ảnh minh họa chính thức (`.jpg`):** **93 thẻ** (khắc phục hoàn toàn lỗi lệch ảnh ở các thẻ STT 49–98 so với phiên bản trước).
- **Chưa có file ảnh `.jpg` chính thức (đang hiển thị khung biểu tượng hóa học vector + nhãn `Chờ minh họa`, không gắn ảnh giả):** **131 thẻ**, gồm:
  - **9 Nguyên tố mới (`HC22-094` → `HC22-102`):** `P` (Photpho), `Br` (Brom), `F` (Flo), `I` (Iot), `K` (Kali), `Mn` (Mangan), `Hg` (Thủy ngân), `Pb` (Chì), `Ba` (Bari).
  - **122 Hợp chất mở rộng (`HC22-103` → `HC22-224`):** Từ `K₂O` (`HC22-103`) đến `Urê CO(NH₂)₂` (`HC22-224`), gồm các Oxit, Axit, Bazơ, Muối, Hợp chất vô cơ khác và 7 Hợp chất hữu cơ (`C₂H₄`, `C₂H₂`, `C₂H₅OH`, `CH₃COOH`, `C₆H₁₂O₆`, `C₁₂H₂₂O₁₁`, `CO(NH₂)₂`).
- **Ghi chú tài liệu đầu vào:** Tệp `ĐỀ XUẤT CHỈNH SỬA.pdf` không có mặt trong thư mục `D:\OOP v1`; toàn bộ yêu cầu đã được đối chiếu đầy đủ với file `prompt chỉnh sửa (1).docx`, file Excel `Bo_the_Hoa_hoc_chien_thuat_THCS_Bo_Bai_Chuan.xlsx`, file Figma `jPjL5iB9p6kg6PuGHYETku`, và 7 ảnh đồ họa trong `D:\OOP v1\Hình ảnh đồ họa\`.
