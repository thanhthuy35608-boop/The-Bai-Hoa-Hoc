# LUẬT CHƠI CHÍNH THỨC — HÓA HỌC CHIẾN THUẬT (MIND DUEL THCS)

Tài liệu quy chuẩn toàn bộ luật thi đấu 1v1, dữ liệu thẻ bài và cơ chế trò chơi áp dụng thống nhất cho cả 3 chế độ (**Đấu nhanh Online**, **Phòng riêng Online**, **Luyện tập AI**).

---

## 1. Mục tiêu trận đấu
- Mỗi người chơi khởi đầu với **4.000 LP** (điểm gốc), có thể hồi tối đa đến **5.000 LP**.
- Đưa LP của đối thủ về **0** để giành chiến thắng ngay lập tức.
- Nếu hết tổng thời gian trận đấu (khi bật giới hạn thời gian) hoặc có người hết bộ bài khi cần rút: người còn **LP cao hơn** thắng; nếu bằng LP thì so tổng **ATK hiện có trên sân**; nếu vẫn bằng nhau thì xử **Hòa**.

## 2. Cấu trúc bộ bài thi đấu chuẩn (40 lá)
Mỗi bộ bài hợp lệ (cả 3 Bộ chuẩn có sẵn lẫn Bộ bài tùy chỉnh) bắt buộc có đúng **40 lá**:
- **32 lá Nguyên tố** (Kim loại / Phi kim)
- **5 lá Bài Phép** (bao gồm Bài Phép thông thường và lá Cân Bằng nguyên tử `CB-∞`)
- **3 lá Bài Bẫy**
- **0 lá Hợp chất** và **0 lá Thử Thách** trong bộ bài 40 lá chính:
  - **188 Hợp chất** được triệu hồi trực tiếp bằng cơ chế **Tổng hợp Hợp chất** từ nguyên liệu trong trận.
  - **1 thẻ Thử Thách Hóa Học** cố định được cấp sẵn ngoài tay bài cho mỗi người chơi (dùng tối đa **5 lần / trận**, mỗi lượt tối đa **1 lần**, rút ngẫu nhiên trong **100 câu hỏi THCS**).
- Mỗi lá bài phải tuân thủ giới hạn số bản sao tối đa (`maxCopies`) theo bộ thẻ chuẩn Excel.

## 3. Cấu trúc bàn đấu đối xứng (5×2)
Mỗi phía bàn đấu gồm:
- **5 ô Nguyên tố / Hợp chất** (khu chiến đấu chính)
- **2 ô Bài Phép / Bẫy dùng chung**
- **Bộ bài chính (Main Deck)** và **Mộ bài (Graveyard)**
- Không hiển thị chồng Extra Deck trên giao diện bàn đấu để giữ sân đấu gọn, rộng, dễ quan sát.

## 4. Khởi đầu trận đấu & Cấu hình thời gian
- Mỗi người chơi rút **5 lá** đầu trận.
- Người đi trước ở **Lượt 1** **không được tấn công**.
- **Rút bù tức thì về 5 lá & Phát thêm +1 lá cuối lượt:**
  - Trong lượt: ngay sau mỗi lần đặt bài Nguyên tố, kích hoạt Bài Phép, úp Bài Bẫy hoặc Tổng hợp Hợp chất, nếu tay bài `< 5` lá thì hệ thống lập tức **rút bù từ Main Deck về đủ 5 lá** (nếu đã có `5` hoặc `6` lá thì không rút bù thêm).
  - **Sau mỗi lượt đánh (khi bấm Kết lượt hoặc hết giờ lượt):** hệ thống đảm bảo tay đủ tối thiểu 5 lá và **phát thêm ngay +1 lá bài từ Main Deck** cho người chơi vừa kết thúc lượt (nếu Main Deck hết khi cần rút/phát sẽ xử `DeckOut`).
- **Cấu hình thời gian:**
  - **Đấu nhanh 1v1 Online:** cố định mặc định **60 giây / lượt** để ghép trận công bằng.
  - **Phòng riêng & Luyện AI:** có thể chọn **Tổng thời gian trận** (`Không giới hạn` mặc định, `15 / 20 / 30 phút`) và **Thời gian mỗi lượt** (`30s`, `60s` mặc định, `90s`, hoặc `120s`).

## 5. Quy tắc rút bù 5 lá, Phát +1 lá cuối lượt & Mức trần tối đa 6 lá (Max = 6)
- Tay bài chuẩn trong lượt là **5 lá** — bất kỳ khi nào đánh bài, kích hoạt Phép, úp Bẫy hoặc Tổng hợp làm tay `< 5` lá, hệ thống tự động rút bù tức thì về đủ **5 lá** (trừ khi hết Main Deck).
- **Phát thêm +1 lá sau mỗi lượt đánh:** Khi kết thúc lượt, người chơi vừa đánh được phát thêm **+1 lá bài** từ Main Deck.
- **Mức trần tay bài (`Max = 6`):** Người chơi được giữ tối đa **6 lá** trên tay (ví dụ tay 5 lá nhận thêm +1 lá cuối lượt hoặc từ `NaCl` lên 6 lá là hợp lệ, không cần bỏ bài).
- **Pha Bỏ bài thừa (`DiscardPending` / Discard Phase):** Trong ván, nếu người chơi nhận thêm bài từ **lá phát cuối lượt (+1 lá)**, **kỹ năng** (như **Điện phân** trả nguyên liệu, **NaCl** rút thêm bài), **hiệu ứng Công – Thủ** hoặc **phần thưởng** khiến số bài **lớn hơn 6 lá**, hệ thống lập tức kích hoạt **pha Bỏ bài thừa (`DiscardPending`)** (nếu xảy ra lúc Kết lượt thì kích hoạt **ngay trước khi chuyển lượt** sang đối thủ):
  - Mọi hành động khác đều bị khóa cho đến khi người chơi chọn bỏ lá bài thừa vào Mộ **hoặc xác nhận lá cũ nhất do hệ thống đề xuất** (viền vàng) cho đến khi còn **6 lá**.
  - Khi bỏ bài thừa xong lúc Kết lượt, hệ thống tự động hoàn tất chuyển lượt sang đối thủ (không phát thêm lá lần 2).
  - Giao diện **không tự động xóa** khi người chơi chưa bấm xác nhận; chỉ tự động bỏ lá cũ nhất cho đến khi còn **6 lá** khi hết thời gian lượt để tránh treo trận.

## 6. Trình tự một lượt đấu
1. **Pha Bỏ bài thừa (`DiscardPending`):** Kích hoạt bất kỳ lúc nào trong ván nếu lá phát thêm, kỹ năng, hiệu ứng Công – Thủ hoặc phần thưởng đẩy tay bài `> 6` lá (bắt buộc chọn bỏ hoặc xác nhận lá cũ nhất đề xuất cho đến khi còn **6 lá**).
2. **Pha Hành động (Action):**
   - Đặt tối đa **1 lá Nguyên tố** vào 1 trong 5 ô trống (Thế Công đặt ngửa hoặc Thế Thủ đặt úp).
   - Kích hoạt tối đa **1 Bài Phép** hoặc úp **1 Bài Bẫy** vào 1 trong 2 ô Phép/Bẫy.
   - Đổi thế Công ↔ Thủ tối đa **1 lần/lượt** cho mỗi lá chưa tấn công.
   - **Tổng hợp Hợp chất** từ nguyên liệu trên tay/sân.
   - Kích hoạt thẻ **Thử Thách Hóa Học** (tối đa 1 lần/lượt, 5 lần/trận; trả lời trong 20 giây; đúng **+300 LP**, sai/hết giờ 0 LP và không trừ LP).
3. **Pha Chiến đấu (Battle — từ Lượt 2):** Tấn công tối đa **1 lần / lượt**.
4. **Kết thúc lượt & Phát thêm +1 lá bài** (nhấn 1 lần để kết lượt, nhận ngay **+1 lá bài** từ Main Deck; nếu tay vượt `> 6` lá sẽ kích hoạt ngay pha Bỏ bài thừa trước khi chuyển lượt; nếu cạn Main Deck sẽ xử `DeckOut`).

## 7. Quy tắc Công – Thủ & Giao chiến
- **Đặt mới ở Thế Công:** đặt **ngửa** (cả 2 bên nhìn thấy).
- **Đặt mới ở Thế Thủ:** đặt **úp** (đối thủ chỉ thấy mặt sau `???` cho đến khi bị tấn công hoặc lật lên).
- **Đổi Công → Thủ:** giữ trạng thái **ngửa**.
- **Đổi Thủ (úp) → Công:** lập tức **lật ngửa**.
- **Quy tắc chung khi giao chiến:**
  - Thẻ bài sau khi được **sử dụng để tấn công** sẽ **KHÔNG bị hủy** (giữ lại trên sân và đánh dấu đã tấn công trong lượt).
  - Thẻ bài **bị tấn công** sẽ **biến mất** khỏi sân (vào Mộ), ngoại trừ trường hợp đặc biệt của lá Thế Thủ ở lần bị tấn công đầu tiên dưới đây:
- **So sánh khi tấn công vào bài Thế Công:**
  - `ATK công > ATK thủ`: chủ bài thủ mất `ATK công − ATK thủ` LP; **lá bị tấn công biến mất**, lá tấn công không bị hủy.
  - `ATK công < ATK thủ`: chủ bài công mất `ATK thủ − ATK công` LP; **lá bị tấn công biến mất**, lá tấn công không bị hủy.
  - `ATK công == ATK thủ`: 0 sát thương LP; **lá bị tấn công biến mất**, lá tấn công không bị hủy.
- **So sánh khi tấn công vào bài Thế Thủ:**
  - **Lần đầu bị tấn công:**
    - `DEF > ATK` (`ATK < DEF`): **lật hiện lá bài thủ** và giữ lại trên sân (đánh dấu đã chịu 1 đòn thủ); chủ bài công chịu phản sát thương `DEF − ATK` LP, **lá tấn công không bị hủy**.
    - `ATK > DEF`: chủ bài thủ mất `ATK − DEF` LP; **lá thủ biến mất**, lá tấn công không bị hủy.
    - `ATK == DEF`: 0 sát thương LP; **lá thủ biến mất**, lá tấn công không bị hủy.
  - **Lần bị tấn công thứ 2:**
    - Vẫn tính chênh lệch LP bình thường (`ATK > DEF` trừ LP chủ bài thủ; `DEF > ATK` phản LP chủ bài công; `ATK == DEF` 0 LP), và **lá thủ luôn biến mất** (lá tấn công không bị hủy).
- **Tấn công trực tiếp:** Khi sân đối thủ không có lá chiến đấu nào (hoặc trường hợp đặc biệt của `Na` khi đối thủ chỉ có `H₂O` đang ngửa), gây trực tiếp bằng `ATK` vào LP đối thủ và **lá tấn công không bị hủy**.

## 8. Quy trình Tổng hợp Hợp chất (Chọn nguyên liệu trước)
1. Bấm **Tổng hợp** (`S`) → chọn các lá **Nguyên tố** trên tay hoặc trên sân (mỗi nguyên tố khác nhau chọn 1 lá) và chọn kèm **1 lá `CB-∞`** nếu tổng hợp hợp chất phức tạp.
2. Bấm **Kiểm tra nguyên liệu**:
   - Hợp chất **đơn giản** (2 nguyên tố và mọi chỉ số ≤ 2, vd `H₂O`, `NaCl`, `CO₂`, `FeO`): không dùng `CB-∞`.
   - Quy ước chuẩn cho `Fe + O`: cả **`FeO`** và **`Fe₂O₃`** đều tổng hợp trực tiếp từ `Fe + O` không cần `CB-∞` (hệ thống liệt kê cả 2 để người chơi chọn); **`Fe₃O₄`** cần `Fe + O + CB-∞`.
   - Hợp chất **phức tạp** (≥ 3 nguyên tố hoặc có chỉ số ≥ 3, trừ ngoại lệ `Fe₂O₃`): bắt buộc kèm 1 lá `CB-∞` trên tay (`CB-∞` chỉ bù chỉ số, không thay thế nguyên tố thiếu).
   - Một số phản ứng cần điều kiện nhiệt (vd `MgO`): cần đã kích hoạt bài phép **`Đun nóng (t°)`** trong lượt.
   - Nếu sân đã đầy 5/5 ô: phải chọn ít nhất 1 nguyên liệu đang nằm trên sân để giải phóng ô.
   - Nếu nguyên liệu không hợp lệ hoặc thiếu điều kiện: báo lỗi chi tiết và **không mất bất kỳ lá bài nào**.
3. **Khác biệt giữa các chế độ:**
   - **Luyện AI Cơ bản:** bật hộp gợi ý công thức khả dụng cho người mới học.
   - **Thử thách AI & Đấu Online:** tắt hoàn toàn gợi ý tự động để người chơi tự vận dụng kiến thức Hóa học THCS.

## 9. Hệ thống Mở khóa & Bộ sưu tập 188 Hợp chất
- Toàn bộ **188 Hợp chất** bắt đầu ở trạng thái **khóa** trong Bộ sưu tập cá nhân (chỉ hiện Mã thẻ & STT).
- Người chơi **không cần mở khóa trước** mới được tổng hợp trong trận; ngay lần đầu tổng hợp thành công bất kỳ hợp chất nào, thẻ đó sẽ **mở khóa vĩnh viễn** cho tài khoản kèm thông báo chúc mừng và âm thanh đặc biệt.
- Hợp chất mở khóa chỉ lưu trong Bộ sưu tập để tra cứu kiến thức & thành tích, **không tự thêm** vào bộ bài thi đấu 40 lá.

## 10. Hệ thống Xếp hạng & Chống gian lận
- Điểm Elo và Bảng xếp hạng **chỉ cập nhật từ trận Online** (Đấu nhanh / Phòng riêng), mỗi trận kết thúc cập nhật đúng 1 lần; luyện AI được thống kê riêng và không làm lệch Elo.
- **16 bậc hạng** cấu hình tập trung trong `data/balance_config.json`:
  - **Đồng III / II / I** (`0 / 950 / 1050`)
  - **Bạc III / II / I** (`1150 / 1230 / 1310`)
  - **Vàng III / II / I** (`1400 / 1500 / 1600`)
  - **Bạch Kim III / II / I** (`1700 / 1800 / 1900`)
  - **Kim Cương III / II / I** (`2020 / 2140 / 2260`)
  - **👑 Giáo Sư** (`≥ 2400 Elo`, `≥ 40 trận Online`, `tỷ lệ thắng ≥ 65%`)
- Cấp bậc hoàn toàn công bằng — không cộng ATK, DEF hay LP.

## 11. Phím tắt chiến thuật trong trận
| Phím | Chức năng |
| --- | --- |
| `1` – `6` | Chọn nhanh lá bài số 1 đến 6 trên tay (`1`–`9` khi đang trong pha Bỏ bài thừa) |
| `S` | Mở khung Tổng hợp Hợp chất |
| `A` | Chọn Thế Công (khi đang chọn lá trên tay) / Tấn công ngay (1 lần nhấn) |
| `D` | Chọn Thế Thủ úp (khi đang chọn lá trên tay) / Đổi thế Công ↔ Thủ |
| `I` | Xem chi tiết & Kiến thức THCS lá bài đang chọn |
| `Enter` | Xác nhận đặt bài / hành động đang chọn |
| `E` | Kết thúc lượt ngay lập tức (1 lần nhấn) |
| `Esc` | Hủy chọn / Hủy mục tiêu / Đóng cửa sổ đang mở |
| `M` | Tắt / Bật toàn bộ âm thanh (Master Mute) |
