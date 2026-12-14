# CHANGELOG — HÓA HỌC CHIẾN THUẬT (MIND DUEL V3)

## [3.1.1] — 2026-12-14

### Cập nhật 3 Bộ bài gợi ý chuẩn luật mới (`data/standard_deck_v2_2.json`)
- Khảo sát lại toàn bộ **25 nguyên tố** (10 Phi kim + 15 Kim loại) trong sheet `Danh sách thẻ` và thiết kế lại 3 bộ bài chuẩn 40 lá (`32 Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy`), tuân thủ 100% giới hạn cột `Số lượng` trên Excel (không dùng `Sơn bảo vệ` có `Số lượng = 0`):
  - `StandardDeckV2_2`: **Bộ chuẩn Cân Bằng — Axit, Bazơ, Hữu cơ & Muối (Khuyên dùng)** (`18 PK : 14 KL`, 104 hợp chất, đủ trọn 8 chất Hữu cơ & 7 muối Florua).
  - `StandardDeck_OxideAssault`: **Bộ chuẩn Oxit — Nhiệt Luyện & Kim Loại Chuyển Tiếp** (`16 PK : 16 KL`, 127 hợp chất, bộ 3 Oxit Sắt, `Cr₂O₃`, `KMnO₄`, `K₂Cr₂O₇`, `FeS/FeS₂`).
  - `StandardDeck_HalogenPrecious`: **Bộ chuẩn Halogen — Kim Loại Quý & Kết Tủa Nặng** (`17 PK : 15 KL`, 124 hợp chất với 55 hợp chất đơn giản, đủ 4 Halogen `F/Cl/Br/I` và dàn kim loại kháng Axit `Au/Ag/Hg/Pb/Cu`).
- Gộp cả 3 bộ bài gợi ý **phủ trọn 25/25 nguyên tố (100%)** và **tổng hợp được 188/188 hợp chất (100% Bộ sưu tập)** (tăng từ 18/25 nguyên tố và 128/188 hợp chất trước đó), bổ sung bài kiểm thử `IT_15` xác minh tự động.

### Cập nhật luật Mức trần tay bài (Max = 6), Phát +1 lá sau mỗi lượt đánh & Pha Bỏ bài thừa
- Cập nhật `data/rules_v2_2.json`, `GameRulesConfig.MaxHandSize = 6` và `MatchSnapshotDto` (`HandLimit = 6`, `PendingEndTurnAfterDiscard`) trong khi giữ nguyên tay bài khởi đầu và rút bù tức thì về **5 lá** (`StartingHandSize = 5`).
- **Luật bổ sung phát +1 lá cuối lượt:** Sau mỗi lượt đánh (`EndTurn` / hết giờ lượt), người chơi vừa đánh được phát thêm **+1 lá bài** từ Main Deck (xử `DeckOut` nếu cạn Main Deck). Nếu lá phát thêm làm tay bài **> 6 lá**, hệ thống **kích hoạt ngay pha Bỏ bài thừa (`DiscardPending`) trước khi chuyển lượt** (bắt buộc chọn bỏ vào Mộ hoặc xác nhận lá cũ nhất được hệ thống đề xuất đến khi còn 6 lá rồi tự động hoàn tất chuyển lượt; hết giờ lượt tự bỏ lá cũ nhất về 6 lá mà không phát trùng).
- Giữa lượt, tay bài **6 lá** được phép giữ hợp lệ (vd nhận +1 lá từ `NaCl` hoặc `Điện phân`); nếu kỹ năng, hiệu ứng Công – Thủ hoặc phần thưởng đẩy số bài **> 6 lá**, `RuleEngine` lập tức kích hoạt pha **Bỏ bài thừa (`TurnPhase.DiscardPending`)**, khóa mọi thao tác khác cho đến khi còn **6 lá** (bảo toàn pha quay về `Action`, `Battle` hoặc `End` cả qua Save/Load).
- Đồng bộ giao diện `MatchArenaPage` (modal pha Bỏ bài thừa hiển thị rõ trạng thái cuối lượt, nút chọn nhanh lá cũ nhất đề xuất, phím tắt `1–6` và `1–9` khi bỏ bài thừa), các modal hướng dẫn, `GAME_RULES.md`, `README.md` và bộ kiểm thử tự động.

## [3.1.0] — 2026-12-11

### 1. Cập nhật luật rút bù TỨC THÌ đảm bảo luôn có 5 lá bài trên tay
- Cập nhật `data/rules_v2_2.json`, `GameRulesConfig`, `Dtos` (`HandLimit = 5`) và `RuleEngine.RefillHandToTarget`: ngay sau mỗi lần đặt Nguyên tố, kích hoạt Phép, úp Bẫy, Tổng hợp Hợp chất (và kiểm tra lại khi kết lượt), hệ thống lập tức rút bù từ `MainDeck` để tay bài **luôn đủ đúng 5 lá** (không rút thừa khi đã đủ 5; hết bài khi kết lượt xử `DeckOut`).
- Giữ pha `TurnPhase.DiscardPending` cho trường hợp hiệu ứng (`Điện phân`, `NaCl`) đẩy tay bài vượt quá 5 lá: người chơi tự chọn bỏ bài thừa xuống 5 lá (chỉ tự bỏ lá cũ nhất khi hết giờ lượt), đồng thời cân bằng nhịp tổng hợp AI (`EasyAiStrategy`/`HardAiStrategy`) tránh AI đốt cạn bộ bài trong 1 lượt.
- Đồng bộ toàn bộ giao diện hướng dẫn, phím tắt (`1–5`), tài liệu `GAME_RULES.md`, `README.md` và cập nhật bộ kiểm thử tự động (**56/56 PASS**).

### 3. Nâng cấp Nhạc nền & Hiệu ứng Âm thanh Anime Card Duel V4 (`audioService.ts`)
- Thiết kế lại hoàn toàn `AudioService` với bộ lập lịch chính xác theo nhịp (Look-ahead Scheduler 25ms) và `DynamicsCompressorNode` trên Master Bus giúp âm thanh dày, trong, không vỡ tiếng.
- **4 cảnh nhạc nền thích ứng tự động:** Sảnh Lab tươi sáng (`116 BPM`, C Major Royal Road), Đấu trí Anime Card Duel (`126 BPM`, D Minor 8 ô nhịp đủ Trống Kick/Snare/Hi-hat, Bass 8th-octave, Hợp âm, Arpeggio & Lead 2 dao động), Kịch tính khi LP ≤ 1.500 hoặc ≤ 10s lượt (`138 BPM` tăng tốc dồn dập), và Thử Thách 20s (`122 BPM` nhịp quiz sôi nổi).
- Nâng cấp toàn bộ hiệu ứng SFX đa tầng (ra bài slam, rút bù liên tiếp `playCardRefill`, bẫy kích hoạt brass stab, phản ứng hóa học sủi bọt/tia điện, tổng hợp 3 giai đoạn Maj9, giao chiến slash + đếm LP, mở khóa chất & fanfare thắng/thua), thêm nút nghe thử 4 cảnh BGM + SFX trong `SettingsPauseModal`.

### 2. Nâng cấp giao diện thẻ bài theo Figma MIND DUEL · V3 IDENTITY SYSTEM
- Cập nhật `tokens.css`, `ChemCard.tsx`, `cards.css` và `arena.css` theo chuẩn hệ thẻ sáng kem V3 trên Figma:
  - Nền giấy kem sáng theo từng họ thẻ (`#f6f6ea`, `#fcf4e6`, `#f8f4ec`, `#fbf3eb`, `#fdf5e6`, `#fdf2e9`) kết hợp viền ngoài 4px cố định theo 6 họ thẻ (**Nguyên tố `#64aee8`**, **Hợp chất `#9b87e8`**, **Phép `#65b989`**, **Bẫy `#f07897`**, **Cân Bằng `#3fc0b5`**, **Thử Thách `#e6b454`**).
  - Viền khung minh họa Hợp chất áp dụng 6 màu phân nhóm hóa học (**Oxit `#55b6cf`**, **Axit `#e77b82`**, **Bazơ/Oxit bazơ `#53b39b`**, **Muối `#a98ce9`**, **Hữu cơ `#e3a34f`**, **Vô cơ khác `#8b9cb2`**).
  - Huy hiệu cấp đồ họa tròn `I / II / III` (**Đồng `#c18a54`**, **Bạc `#dce6f1`**, **Vàng `#f4c95d`**), ô công thức `#fffcf1`, thanh phân loại đặc màu hiển thị `ATK` (`#a23c18`) · `DEF` (`#00635a`) hoặc `KÍCH HOẠT / THEO HIỆU ỨNG`, khung hiệu ứng ngà `#fffcf6` viền `#dadfd3`.
  - Đồng bộ hoàn toàn giữa `ChemCardFull` (Thư viện / Chi tiết), `HandMiniCard`, `FieldMonsterCard`, `DedicatedChallengeCard` và `LockedCompoundCard` (mặt sau Extra Deck `#171b39`).

---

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
