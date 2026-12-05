# CHANGELOG — HÓA HỌC CHIẾN THUẬT (MIND DUEL V3)

## [3.0.0] — 2026-12-05

### 1. Đồng bộ toàn bộ dữ liệu chính thức từ Excel (224 thẻ & 100 câu hỏi)
- Đồng bộ toàn bộ 8 sheet từ `Bo_the_Hoa_hoc_chien_thuat_THCS_Bo_Bai_Chuan.xlsx` vào bộ dữ liệu JSON trong `data/`:
  - `data/cards.json`: nâng cấp từ 93 thẻ lên **224 thẻ chính thức** (**36** Main Deck + **188** Hợp chất Extra Deck).
  - Cập nhật phân loại hóa học cụ thể (`chemicalClass`): `Kim loại`, `Phi kim`, `Oxit axit`, `Oxit bazơ`, `Oxit lưỡng tính`, `Oxit trung tính`, `Axit`, `Bazơ`, `Muối`, `Hợp chất hữu cơ`, `Hợp chất vô cơ khác`, `Bài phép`, `Cân bằng nguyên tử`, `Bài bẫy`, `Thử thách hóa học`.
  - Chuẩn hóa chỉ số ATK/DEF theo Excel mới nhất (`Na 400/500`, `Al 500/600`, `Fe 600/500`, `Cu 500/600`, `Ca 500/400`, `Mg 400/500`, `Zn 500/500`, `Ag 600/800`) và áp dụng quy ước `Fe + O` tạo trực tiếp cả `FeO` và `Fe₂O₃` không cần `CB-∞`, còn `Fe₃O₄` cần `Fe + O + CB-∞`.
  - Ánh xạ chính xác **93 ảnh minh họa chính thức** theo `(deckSection, formula/name)`, khắc phục hoàn toàn lỗi lệch mã ảnh ở các lá STT 49–98 của phiên bản cũ. **131 thẻ** mới chưa có file `.jpg` chính thức được giữ `artworkPath: ""` và hiển thị biểu tượng hóa học vector sạch sẽ (tuyệt đối không gắn ảnh giả/sai chất).
  - `data/questions_v2_2.json`: mở rộng lên **100 câu hỏi trắc nghiệm Hóa học THCS** (`Q-001`..`Q-100`).
  - `data/standard_deck_v2_2.json`: cập nhật **3 bộ bài chuẩn 40 lá** (`StandardDeckV2_2`, `StandardDeck_OxideAssault`, `StandardDeck_AcidBaseControl`), mỗi bộ đúng **32 Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy**.
  - `data/rules_v2_2.json` & `data/balance_config.json`: chuẩn hóa bàn đấu `5×2`, giới hạn tay `6` lá, thời gian trận tùy chọn (`0` = không giới hạn), `reconnectGraceSeconds: 120`, và **16 bậc hạng** từ **Đồng III** đến **Giáo Sư**.

### 2. Hồ sơ người chơi mở rộng & Bảo mật riêng tư
- Bổ sung `Role` (`Student`/`Teacher`), `SchoolName`, `ClassName`, `BirthYear`, `ActiveDeckId`, thống kê tách biệt **Online Xếp hạng** vs **Luyện AI**, chuỗi thắng (`CurrentWinStreak`/`BestWinStreak`), và hỗ trợ tải ảnh đại diện từ máy (nén `<canvas>` client-side + kiểm tra dung lượng/định dạng trên server).
- Tích hợp tự động nâng cấp schema SQLite an toàn (`EnsureSchemaUpgradedAsync`) khi khởi động.
- Bảo mật tuyệt đối: `SchoolName`, `ClassName`, `BirthYear` chỉ trả về cho chính chủ ở `/api/profile/me`, hoàn toàn không xuất hiện trên `/api/leaderboard`.

### 3. Bàn đấu 5×2, Giao diện sáng rõ & Thẻ tỷ lệ chuẩn 5:8
- Nâng độ sáng và tương phản phòng thí nghiệm Sci-Fi (`tokens.css`, `global.css`, `arena.css`).
- Đổi bố cục bàn đấu sang đối xứng **5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy dùng chung** cho cả 2 phía; **gỡ bỏ hoàn toàn khu vực Extra Deck** khỏi màn hình bàn đấu.
- Đồng bộ **tỷ lệ thẻ 5:8** (`aspect-ratio: 5 / 8`) bằng component dùng chung `ChemCard` ở mọi màn hình (Thư viện, Bộ sưu tập, Bài trên tay, Bài trên sân, Banner giao chiến).
- Loại bỏ đoạn kiến thức THCS dài khỏi mặt thẻ tiêu chuẩn; đưa toàn bộ Kiến thức THCS, Phân loại chất và Quy tắc Tổng hợp vào `CardDetailModal`.

### 4. Luật chiến đấu, Giới hạn 6 lá trên tay & Hiệu ứng trực tiếp
- Kiểm toán và chuẩn hóa luật Phòng thủ: đặt mới ở Thế Thủ → **úp bài**; đổi Công → Thủ → **giữ ngửa**; đổi Thủ (úp) → Công → **lật ngửa**; đầy đủ 3 trường hợp `ATK > DEF`, `ATK < DEF`, `ATK == DEF`.
- Triển khai giới hạn **6 lá trên tay** (`TurnPhase.DiscardPending`), chặn mọi thao tác khác cho đến khi người chơi xác nhận bỏ bài thừa (gợi ý lá cũ nhất; chỉ tự bỏ khi hết giờ lượt).
- Bổ sung hiệu ứng thị giác trực tiếp trên bàn đấu (`EffectVisualDto`: nháy ô sân, badge thay đổi chỉ số, thông báo hiệu ứng Phép/Bẫy/Tổng hợp) và thay overlay giao chiến toàn màn hình bằng **thanh trượt gọn không chặn thao tác** (2.4s, bấm để đóng ngay).

### 5. Bộ bài 40 lá chuẩn, Trình tạo bộ bài tùy chỉnh & Tổng hợp chọn nguyên liệu trước
- Triển khai `DeckAndCollectionService` + REST API `/api/decks/*` cho phép xem 3 bộ chuẩn, tạo/sửa/xóa/kiểm tra/chọn bộ bài tùy chỉnh 40 lá theo đúng tỷ lệ `32 Nguyên tố + 5 Phép/CB-∞ + 3 Bẫy` và `0 Hợp chất`.
- Thiết kế lại hoàn toàn luồng **Tổng hợp Hợp chất (Material-First)** qua `POST /api/matches/{id}/synthesis/check`: chọn nguyên liệu → kiểm tra phản ứng → hiển thị nhiều hợp chất hợp lệ (vd `Fe + O` → chọn `FeO` hoặc `Fe₂O₃`) hoặc báo rõ điều kiện còn thiếu mà không mất bài; khóa chống bấm đúp theo `actionId`.
- Tách biệt chế độ chơi: **AI Cơ bản** bật gợi ý công thức cho người mới; **Thử thách AI** & **Online** tắt gợi ý tự động (`allowSynthesisHints = false`).

### 6. Hệ thống Mở khóa 188 Hợp chất
- Tạo bảng SQLite `PlayerUnlockedCards` lưu tiến trình khám phá vĩnh viễn theo từng tài khoản.
- Toàn bộ 188 hợp chất khởi đầu ở trạng thái khóa (API ẩn hoàn toàn Tên/Công thức/Ảnh/ATK/DEF/Hiệu ứng/Kiến thức, chỉ hiện `CardCode` + `STT`). Tổng hợp hợp lệ lần đầu tự mở khóa vĩnh viễn, phát SFX + toast chúc mừng và cập nhật tiến độ `Đã khám phá X/188`.

### 7. Phím tắt, Âm thanh nâng cấp, BXH, Reconnect, Tùy chọn thời gian & Hướng dẫn
- Hệ thống phím tắt đầy đủ: `1–6`, `S`, `A`, `D`, `E` (xác nhận chống bấm nhầm), `I`, `Enter`, `Esc`, `M` + modal `ShortcutHelpModal`.
- Nâng cấp `audioService.ts`: thêm Master Volume, Master Mute, hiệu ứng phản ứng hóa học khi tổng hợp, mở khóa hợp chất, khiên bảo vệ, tăng chỉ số, và bộ chống chồng tiếng.
- Nâng cấp BXH: bục vinh danh Top 3, tiến độ thăng hạng cá nhân, tìm kiếm & lọc theo bậc hạng, chỉ dùng dữ liệu thật từ DB, tách biệt hoàn toàn Elo Online khỏi luyện AI.
- Thêm `GET /api/matches/active` và banner **"Quay lại trận đấu"** trên Trang chủ cho trận dang dở; hiển thị đếm ngược chờ kết nối lại của đối thủ (`120s`).
- Cho phép tùy chọn tổng thời gian trận (`Không giới hạn / 15 / 20 / 30 phút`) và thời gian lượt (`30 / 60 / 90 / 120s`) trước trận AI, Phòng riêng và Đấu nhanh.
- Viết lại trang Hướng dẫn 13 mục gọn dễ hiểu cho học sinh THCS và thêm modal Hướng dẫn nhanh ngay trong trận (không làm mất trạng thái trận).

### Sửa lỗi sau kiểm thử E2E trình duyệt
- Sửa phím tắt `M` trong `MatchArenaPage.tsx` đọc đúng thuộc tính `nextAudio.masterMuted` thay vì kiểm tra truthy trên object `AudioSettingsDto`, đồng thời đồng bộ lưu lên server.
- Đổi `.top-nav` sang `position: static` ở màn hình hẹp (`≤ 980px`) để tránh che phủ tiêu đề trang khi thanh điều hướng xuống dòng.
- Thêm `flexWrap: 'wrap'` cho thanh tiêu đề gợi ý trong `SynthesisModal.tsx` để không bị ép dòng trên viewport nhỏ.
