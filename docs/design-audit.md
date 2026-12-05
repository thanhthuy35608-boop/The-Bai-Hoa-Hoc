# KIỂM TOÁN THIẾT KẾ FIGMA (`docs/design-audit.md`)

**Nguồn Figma:** `https://www.figma.com/design/jPjL5iB9p6kg6PuGHYETku/Untitled?node-id=0-1&t=5UxSR4zY6QgAAoMR-1` (`fileKey: jPjL5iB9p6kg6PuGHYETku`)  
**Trạng thái truy cập:** **Đã kiểm toán trực tiếp qua Figma MCP (`get_metadata`, `get_design_context`, `get_variable_defs`)** kết hợp đối chiếu pixel-chính-xác trên bộ ảnh xuất PNG 2× gốc trong `Hình ảnh đồ họa/`.  
- `get_variable_defs(nodeId="4:2")` trả về `{}` → File Figma **chưa định nghĩa Figma Variables**, toàn bộ màu sắc/kích thước được gán trực tiếp (inline) trên từng node. Ở Giai đoạn B, nhóm sẽ gom toàn bộ giá trị trích xuất chính xác dưới đây vào tệp `tokens.css` dùng chung.
- Các đường dẫn asset tạm từ Figma MCP hết hạn sau 7 ngày → Ở Giai đoạn B bắt buộc tải cục bộ vào `client/public/assets/` hoặc tái dùng ảnh gốc trong `Hình ảnh đồ họa/`, **tuyệt đối không** trỏ URL Figma tạm khi chạy ứng dụng.

---

## 1. Kiểm kê Toàn bộ Frames trên Figma (`Page 1`, node `0:1`)

| Node ID | Tên Frame trên Figma | Kích thước Canvas | Tệp PNG 2× tương ứng trong workspace | Màn hình / Khu vực code tương ứng |
|---|---|---|---|---|
| `4:2` | `Hóa học chiến thuật · Đồ họa game 1v1` | `1024 × 576 px` (`16:9`) | `Hóa học chiến thuật · Đồ họa game 1v1.png` | `MatchArenaPage` (Màn đấu 1v1 chính) |
| `14:2` | `Main Deck · Bộ thẻ hóa học V2.2` | `2224 × 5738 px` (8 hàng × 5 lá = 40 lá) | `Main Deck · Bộ thẻ hóa học V2.2.png` | `DeckCatalogPage` (Tab Main Deck 40 lá chuẩn) |
| `14:48` | `HC22-001-01 · Hiđro` (nằm trong `14:2`) | `400 × 640 px` (tỷ lệ dọc `5:8`) | Cắt từ `Main Deck · Bộ thẻ hóa học V2.2.png` | `ChemCard` Component chuẩn (`full` / `modal`) |
| `14:27` | `Extra Deck · Bộ thẻ hóa học V2.2` | `2224 × 3050 px` (4 hàng × 5 lá = 20 lá) | `Extra Deck · Bộ thẻ hóa học V2.2.png` | `DeckCatalogPage` (Tab Extra Deck 20 hợp chất chuẩn) & `SynthesisModal` |
| `84:2` | `Main Deck dự phòng · 13 loại` | `2224 × 2378 px` (3 hàng = 13 lá) | `Main Deck dự phòng · 13 loại.png` | `DeckCatalogPage` (Nhãn *"Thẻ dự phòng / phiên bản mở rộng"*) |
| `84:20` | `Extra Deck mở rộng · 56 loại` | `2224 × 8426 px` (12 hàng = 56 lá) | `Extra Deck mở rộng · 56 loại.png` | `DeckCatalogPage` (Nhãn *"Thẻ mở rộng"* — phụ thuộc chốt `OQ-02`) |

> **Xác nhận trung thực:** Cây XML đầy đủ của `Page 1` xác nhận Figma **chỉ có đúng 5 top-level frames** trên và **không có** frame cho Login/Register, Main Menu, Profile, Quick Match Queue, Create/Join Room, Room Lobby, History/Leaderboard, Settings/Pause, Match Result. Toàn bộ các màn này được đánh dấu là **"Màn mở rộng do nhóm thiết kế từ Design System của `4:2` & `14:2`"** (xem wireframe tại `docs/UI_SCREEN_MAP.md`).

---

## 2. Design System Tokens Chính xác (Trích xuất trực tiếp từ Figma MCP & PNG 2×)

### 2.1. Bảng màu Bề mặt & Phòng thí nghiệm Sci-Fi
| Token CSS đề xuất | Giá trị chính xác từ Figma | Vị trí sử dụng (Node ID) |
|---|---|---|
| `--bg-arena-canvas` | `#04142e` | Nền gốc bàn đấu (`4:2`) |
| `--bg-card-shell` | `#101f39` | Khung nền ngoài thẻ đầy đủ (`14:48` và toàn bộ `14:2`, `14:27`) |
| `--bg-card-badge` | `#142b46` | Nền vòng tròn cấp viền `40×40px` (`14:48`) |
| `--bg-card-formula` | `#07152e` | Ô công thức hóa học `74×44px` (`14:48`) |
| `--bg-card-statbar` | `#07152c` | Thanh Loại thẻ + ATK/DEF `372×40px` (`14:48`) |
| `--card-ivory-bg` | `#f1f0e4` | Khung kem Hiệu ứng & Kiến thức THCS `372×162px` (`14:48`) |
| `--card-ivory-heading` | `#36526a` | Tiêu đề `HIỆU ỨNG · THEO EXCEL` (`10px Bold`) |
| `--card-ivory-body` | `#142638` | Chữ hiệu ứng chính (`14px/18px Medium`) |
| `--card-ivory-subhead` | `#617589` | Tiêu đề `KIẾN THỨC THCS` (`9px Bold`) |
| `--card-ivory-note` | `#496075` | Chữ kiến thức hóa học (`11px/14px Medium`) |
| `--card-title-light` | `#f4f8ff` | Tên lá bài trên thẻ full (`23px Bold`) |
| `--card-meta-muted` | `#9db6d0` | Chân thẻ `STT 001 · BẢN 01` (`10px Medium`) |

### 2.2. Bảng màu 6 Loại thẻ (Accent cho viền tranh, ô công thức & nhãn loại)
| Loại thẻ | Token CSS | Mã HEX chuẩn Figma | Node kiểm chứng |
|---|---|---|---|
| **Nguyên tố / đơn chất** | `--cat-element` | `#48c8fa` | `14:48` (`Hiđro`), `14:108` (`Oxi`), `14:408` (`Sắt`) |
| **Hợp chất (Extra Deck)** | `--cat-compound` | `#bc92ff` | `14:848` (`Nước`), `14:1078` (`Sắt(III) oxit`) |
| **Bài phép (Spell)** | `--cat-spell` | `#6bf1a6` | `14:528` (`Đun nóng`), `14:548` (`Axit loãng`) |
| **Bài bẫy (Trap)** | `--cat-trap` | `#f18bda` | `14:628` (`Trung hòa`) |
| **Cân Bằng nguyên tử (`CB-∞`)** | `--cat-balance` | `#51f3d2` | `14:708` (`Cân Bằng nguyên tử`) |
| **Thử Thách (`ABCD`)** | `--cat-challenge` | `#ffdc66` | `14:768` (`Thử thách: Nguyên tử`), `14:808` (`Nước`) |

### 2.3. Cấp viền đồ họa (CHỈ phân biệt hình thức — KHÔNG cộng chỉ số)
| Cấp viền | Token CSS | Mã HEX chuẩn Figma | Áp dụng thực tế trên Figma |
|---|---|---|---|
| `I · ĐỒNG` | `--tier-bronze` | `#d99a69` | Nguyên tố / đơn chất (`14:48`..`14:508`) |
| `II · BẠC` | `--tier-silver` | `#cee5f6` | Bài phép, Bài bẫy, Thử Thách, Hợp chất bậc cơ bản (`H₂O`, `NaCl`, `CO₂`, `MgO`) |
| `III · VÀNG` | `--tier-gold` | `#ffe18a` | `Cân Bằng nguyên tử`, Hợp chất phức tạp bậc cao (`Fe₂O₃`, `HCl`, `NaOH`, `CaCO₃`, `CuSO₄`, `Ca(OH)₂`) |

### 2.4. Màu HUD, Sân đấu & Thẻ thu gọn trên tay (`4:2`)
- **Thanh LP Đối thủ (`4:30`, `4:31`):** Nền `#070f2a`, viền `1px #4777ab` (`204×13px`, `radius: 5px`); thanh máu `#fa504a` (`h: 9px`, `glow: 0 0 7px rgba(255,84,84,0.7)`).
- **Thanh LP Người chơi (`4:212`, `4:213`):** Nền `#071e34`, viền `1px #286888` (`158×11px`, `radius: 4px`); thanh máu `#36f28e` (`h: 7px`, `glow: 0 0 8px rgba(44,255,158,0.85)`).
- **Nhãn Rank & Đồng hồ:** Rank `#ffd557` (`11px Bold`); Mode badge `#fff1af` (`10px Bold`); Đồng hồ trận `30:00` `#ffed9a` (`22px Bold`); Trạng thái lượt `#ffe275` (`10px Bold`); Đồng hồ lượt `60 GIÂY` `#ffe372` (`17px Bold`); Dòng cảnh báo an toàn `#c2def5` (`9px Medium`).
- **3 Ô Nguyên tố / Hợp chất mỗi bên (`4:92..4:176`):** `110 × 116 px`, nền `#06335b` (`opacity: 0.83`), viền `2px solid #83dcff`, `radius: 5px`, `box-shadow: 0 0 9px rgba(25,170,255,0.65)`, thanh góc sáng `16×2px` `#e2f9ff`.
- **Chồng Bộ bài chính (`4:67..4:70`):** 3 lớp xếp lệch `3px`, `82 × 99 px`, nền `#083965`, viền `1px #5bddff`, lưng trong `68 × 84 px` nền `#063252`.
- **Ô Mộ (`4:83`, `4:147`):** `82 × 99 px`, nền `#142341`, viền `1px #9aaed6`, `glow: 0 0 9px rgba(154,174,214,0.65)`, chữ phụ `#cbd8ec`.
- **Ô Bài phép (`4:113`, `3:5`, `4:177`, `3:3`):** `82 × 99 px`, nền `#1b164b`, viền `1px #c78dff`, lưng trong `68 × 84 px` nền `#231b55` (`glow: 0 0 6px rgba(199,141,255,0.3)`).
- **Thẻ thu gọn trên tay (`4:10..4:18`, `76 × 110 px`, `radius: 4px`):** Nền gradient đứng `linear-gradient(180deg, #fff4cb 0%, <tint> 55%, #cda66b 100%)`, khung tranh `68 × 51 px` viền `0.6px #705b39`:
  - Nguyên tố khí/nhẹ (`Hiđro` `4:10`): viền `#6cd8ff`, tint `#e1f5ff`
  - Nguyên tố hoạt động/Oxi (`Oxi` `4:12`): viền `#ffb64c`, tint `#ffebb4`
  - Cân Bằng (`CB-∞` `4:14`): viền `#72f5bb`, tint `#d8f5c5`
  - Thử Thách (`4:16`): viền `#cb97ff`, tint `#f4d9ff`
  - Bài phép (`Axit loãng` `4:18`): viền `#85e49b`, tint `#e3f3c4`

---

## 3. Hình học & Typography Chính xác (`Inter`)

### 3.1. Bố cục Bàn đấu `4:2` (`1024 × 576 px`, scale mượt lên `1280×720` – `1920×1080`)
- `top: 0`, `h: 106px` — **HUD trận đấu (`4:4`):** Khung đối thủ (`340×88`), Tên game + Chế độ + Đồng hồ `30:00` ở giữa, Bộ đếm `BỘ BÀI / MỘ / EXTRA` (`306×64`) bên phải.
- `top: 110px`, `h: 140px` — **Sân đấu đối thủ (`4:5`):** Trái: Bộ bài (`x: 42`) + Mộ (`x: 168`); Giữa: 3 ô Nguyên tố/Hợp chất (`x: 322, 456, 590`); Phải: 2 ô tím (`x: 744, 879`).
- `top: 250px`, `h: 28px` — **Dải phân cách chiến trường (`4:6`):** `❯❯❯ KHU VỰC ĐẤU ❮❮❮` (`15px Bold #ffffff`, mũi tên `17px Bold #5bbfff`).
- `top: 280px`, `h: 140px` — **Sân đấu của bạn (`4:7`):** Đối xứng chính xác với sân đối thủ.
- `top: 420px`, `h: 122px` — **Bài trên tay và điều khiển (`4:8`):** Trái: Khung người chơi (`288×105`); Giữa (`x: 312..708`): Quạt thẻ trên tay (`76×110`, gap `4px`) + nhãn `BÀI TRÊN TAY (N)`; Phải (`x: 748` & `878`): Lưới nút 2×2 (`ĐẶT BÀI` `120×42`, `TỔNG HỢP` `132×42`, `TẤN CÔNG` `120×42`, `KẾT THÚC LƯỢT` `132×42`, icon `24×24`) + dòng giới hạn lượt `8px Bold #badfff`.
- `top: 542px`, `h: 34px` — **Dải thông tin lượt (`4:9`):** Cảnh báo an toàn thí nghiệm bên trái, `LƯỢT XX · LƯỢT CỦA BẠN` ở giữa, `THỜI GIAN LƯỢT · 60 GIÂY` bên phải.

### 3.2. Cấu trúc Thẻ đầy đủ `14:48` (`400 × 640 px`, tỷ lệ `5:8`)
- Khung ngoài: `400×640px`, `border: 3px`, `radius: 14px`, `padding: 14px`, `gap: 6px`, `shadow: 0 0 16px rgba(<accent>, 0.2)`.
- Hàng đầu: Huy hiệu cấp `40×40px` + Tên thẻ (`23px Bold #f4f8ff`) + Ô công thức `74×44px` (`24px Bold <accent>`).
- Khung minh họa: `372×310px`, `border: 1px <accent>`, `radius: 6px`.
- Thanh loại & chỉ số: `372×40px`, `padding: 0 10px`, loại thẻ `13px Bold <accent>`, `ATK/DEF` `15px Bold #ffffff`.
- Khung kem nội dung: `372×162px`, `padding: 10px 12px`, tách biệt 2 phần **Hiệu ứng · Theo Excel** và **Kiến thức THCS**.
- Chân thẻ: `372×20px`, mã thẻ `HC22-xxx-xx` (`11px Bold <tier>`) trái, `STT xxx · BẢN xx` (`10px Medium #9db6d0`) phải.
- **Lưới Catalog (`14:2`, `14:27`):** Rộng `2224px` (padding `48px`, vùng nội dung `2128px`), **5 cột × 400px** (`gap: 32px`), responsive giảm còn 3 cột (tablet) / 2 cột (nhỏ) giữ nguyên tỷ lệ `5:8`.

---

## 4. Phân rã Component React Tái sử dụng theo Figma

| Component React (`ChemistryCardGame.Client`) | Biến thể (Variants) & Trạng thái (States) | Ánh xạ Node Figma |
|---|---|---|
| `<ChemCard />` | `full` (`400×640` catalog/modal), `hand` (`76×110` gradient tay bài), `field` (`110×116` trên ô sân kèm huy hiệu Công/Thủ & modifier), `faceDown` (lưng bài nguyên tử `#083965`/`#5bddff`). States: `default`, `hover`, `selected`, `targetable`, `disabled`, `attacked`. | `14:48`, `4:10..4:18`, `4:69` |
| `<PlayerHudCard />` | Biến thể `opponent` (`#fa504a`, `340×88`) & `self` (`#36f28e`, `288×105`), hiển thị avatar `84×84`, tên, rank `#ffd557`, `currentLp / 5.000 LP`, trạng thái kết nối. | `4:20..4:31`, `4:202..4:213` |
| `<MatchHeaderClock />` | Tên game, pill chế độ `#fff1af` (`ĐẤU 1V1 · BỘ CHUẨN` / `PHÒNG RIÊNG` / `LUYỆN AI`), đồng hồ đếm ngược `30:00` `#ffed9a` đồng bộ server. | `4:32..4:49` |
| `<DeckPileCounter />` | Bộ đếm `BỘ BÀI`, `MỘ`, `EXTRA` kèm icon `30×30` + click mở danh sách Mộ / Extra Deck. | `4:50..4:66`, `4:67..4:91` |
| `<DuelBoardGrid />` | 3 ô Nguyên tố/Hợp chất (`#06335b`/`#83dcff`) + khu Phép/Bẫy tím (`#1b164b`/`#c78dff`, chốt theo `OQ-05`) đối xứng qua thanh `❯❯❯ KHU VỰC ĐẤU ❮❮❮`. | `4:5`, `4:6`, `4:7` |
| `<TacticalActionPad />` | Lưới 2×2 đúng kích thước & thứ tự: `ĐẶT BÀI`, `TỔNG HỢP`, `TẤN CÔNG`, `KẾT THÚC LƯỢT` + dòng trạng thái giới hạn lượt `#badfff`. | `4:251..4:283` |
| `<TurnFooterBar />` | Thanh chân `34px`: cảnh báo an toàn thí nghiệm trái, `LƯỢT XX · LƯỢT CỦA BẠN` giữa, đồng hồ lượt `60 GIÂY` phải. | `4:9` (`4:214..4:224`) |
| `<SynthesisModal />` | Quy trình 4 bước nguyên tử: Chọn công thức Extra Deck → Chọn nguyên liệu → Hiển thị chi phí & yêu cầu `CB-∞` → Xác nhận / Hủy hoàn nguyên. | Mở rộng từ hệ màu `#07152e`/`#bc92ff` |
| `<ChallengeQuestionModal />` | Câu hỏi A/B/C/D đã xáo ở server, đồng hồ đếm ngược 20s, khóa đáp án 1 lần, hiển thị giải thích THCS sau khi server chấm. | Mở rộng từ hệ màu `#ffdc66` |
| `<CardDetailModal />` | Phóng to chuẩn `14:48`: tách rõ **"HIỆU ỨNG · THEO EXCEL"** và **"KIẾN THỨC THCS"** + cảnh báo an toàn thí nghiệm. | `14:48` |
| `<AudioSettingsControl />` | Bật/tắt riêng BGM & SFX, thanh trượt âm lượng, lưu bền vững vào `localStorage` & `PlayerProfile`. | Mở rộng theo Design System |

---

## 5. Ghi nhận Xung đột Thiết kế – Dữ liệu (Chuyển sang `OPEN_QUESTIONS.md`)
1. **Số ô Bài Phép (`4:2`):** Figma vẽ 2 ô tím (`4:113` / `3:5`, `4:177` / `3:3`), tuy nhiên kiểm tra tên layer XML cho thấy khung nhãn gốc đều mang tên **`Nhãn Extra`** (`4:122`, `3:24`, `4:186`, `3:29`) rồi mới đổi chữ thành `BÀI PHÉP 1` & `BÀI PHÉP 2`. Trong khi đó Excel V2.2 chốt **1 vị trí Bài phép/Bẫy** → Xem `OQ-05` (gợi ý: 1 ô `BÀI PHÉP/BẪY` + 1 ô `EXTRA DECK · 20` để vừa giữ đối xứng đồ họa `4:2`, vừa đúng 100% luật Excel!).
2. **Sai lệch chữ trên một số lá thẻ trong `14:2` & `14:27`:** Chú thích canvas ghi cần đối chiếu sheet V2 trước phát hành (cùng các mã gốc `10`, `27`, `59` được nhắc) → Xem `OQ-06`.
3. **Thiếu 9+ màn hình ngoài bàn đấu/catalog trên Figma:** Thiết kế mở rộng đồng bộ Design System và trình bày wireframe trong `docs/UI_SCREEN_MAP.md` → Xem `OQ-07`.
