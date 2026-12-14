# HÓA HỌC CHIẾN THUẬT — MIND DUEL (V3 · THCS)

Ứng dụng Web Game thẻ bài chiến thuật Hóa học THCS 1v1 theo lượt, xây dựng trên kiến trúc **Clean Architecture + Pure C# OOP Core (.NET 10) + ASP.NET Core / SignalR + SQLite EF Core + React 18 / TypeScript / Vite**.

---

## 1. Tính năng nổi bật (Phiên bản V3)
- **Dữ liệu chính thức đồng bộ 100% từ Excel:** **224 loại thẻ** (**36** Main Deck + **188** Hợp chất phân loại chất cụ thể: *Oxit axit, Oxit bazơ, Oxit lưỡng tính, Oxit trung tính, Axit, Bazơ, Muối, Hợp chất hữu cơ, Hợp chất vô cơ khác*), **100 câu hỏi Thử Thách THCS**, **11 chủ đề kiến thức**.
- **Hệ thống Bộ bài 40 lá chuẩn & Tùy chỉnh:** Đúng **32 Nguyên tố + 5 Bài Phép (gồm `CB-∞`) + 3 Bài Bẫy** (0 Hợp chất trong bộ bài chính). Có sẵn **3 bộ bài chuẩn** và **Trình tạo bộ bài tùy chỉnh** kiểm định chặt tỷ lệ và giới hạn bản sao.
- **Bàn đấu đối xứng 5×2 sáng rõ & Thẻ chuẩn Figma V3 tỷ lệ 5:8:** 5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy dùng chung, giao diện thẻ bài sáng chuẩn **MIND DUEL · V3 IDENTITY SYSTEM** (6 màu viền họ thẻ, 6 dải nhấn phân nhóm Hợp chất, huy hiệu cấp I–III, ATK/DEF nổi bật), luật **rút bù tức thì về 5 lá trong lượt + phát thêm +1 lá bài sau mỗi lượt đánh** kết hợp **mức trần tối đa 6 lá (`Max = 6`)** (tự động kích hoạt ngay pha **Bỏ bài thừa `DiscardPending`** trước khi chuyển lượt hoặc giữa lượt nếu tay > 6 lá, người chơi chọn bỏ vào Mộ hoặc xác nhận lá cũ nhất được hệ thống đề xuất đến khi còn 6 lá), hiệu ứng Phép/Bẫy trực tiếp trên sân và thanh thông báo giao chiến gọn không chặn thao tác.
- **Tổng hợp Hợp chất chọn nguyên liệu trước (Material-First):** Chọn nguyên tố → kiểm tra phản ứng → hỗ trợ nhiều sản phẩm hợp lệ từ cùng nguyên liệu (`Fe + O` → chọn `FeO` hoặc `Fe₂O₃`; `Fe + O + CB-∞` → `Fe₃O₄`). **AI Cơ bản** bật gợi ý cho người mới; **Thử thách AI & Online** tắt gợi ý tự động.
- **Bộ sưu tập Khám phá 188 Hợp chất:** Khởi đầu khóa 100% (ẩn danh tính & chỉ số), tự động **mở khóa vĩnh viễn** theo từng tài khoản khi tổng hợp thành công lần đầu.
- **3 Chế độ chơi thực chất & Cấu hình thời gian:** Đấu nhanh Online 1v1, Phòng riêng (mã 6 ký tự), Luyện AI (Cơ bản / Thử thách) với tùy chọn tổng thời gian trận (`Không giới hạn / 15 / 20 / 30 phút`) & thời gian lượt (`30–120s`), cùng nút **Quay lại trận đấu** trên Trang chủ.
- **Hồ sơ riêng tư, Xếp hạng 16 bậc, Phím tắt & Âm thanh Anime Duel V4:** Hỗ trợ vai trò Học sinh/Giáo viên, ảnh đại diện tải lên, bảo mật Trường/Lớp/Năm sinh khỏi BXH, 16 bậc hạng (**Đồng III → Giáo Sư**) tách bạch Elo Online khỏi luyện AI, bộ phím tắt `1–6, S, A, D, E, I, Enter, Esc, M` và động cơ âm thanh **Web Audio V4** (nhạc nền thích ứng 4 cảnh: Sảnh 116 BPM / Đấu trí 126 BPM / Kịch tính LP thấp 138 BPM / Thử Thách 20s + Master Limiter + SFX nhiều tầng).

---

## 2. Hướng dẫn Cài đặt, Build & Khởi chạy

### Yêu cầu môi trường
- **.NET SDK 10.0+** (`dotnet --version`)
- **Node.js 20/22+** (`node -v`) — để build lại giao diện React (`npm` hoặc `npm.cmd` trên PowerShell Windows)

### Bước 1: Build Frontend (React + TypeScript + Vite → `WebApi/wwwroot`)
```powershell
cd src\ChemistryCardGame.Client
npm.cmd install
npm.cmd run build
cd ..\..
```

### Bước 2: Chạy toàn bộ 58 Automated Tests
```powershell
dotnet test ChemistryCardGame.sln
```
- `ChemistryCardGame.Core.Tests`: **39/39 PASS**
- `ChemistryCardGame.Application.Tests`: **5/5 PASS**
- `ChemistryCardGame.IntegrationTests`: **14/14 PASS**

### Bước 3: Khởi chạy máy chủ Web Game
```powershell
dotnet run --project src\ChemistryCardGame.WebApi --urls http://localhost:5090
```
Mở trình duyệt tại **`http://localhost:5090`** (có thể mở thêm cửa sổ ẩn danh để kiểm thử 2 người chơi đấu Online 1v1 thời gian thực).

---

## 3. Tài liệu chính của dự án
- [CHANGELOG.md](CHANGELOG.md) — Toàn bộ thay đổi phiên bản V3
- [GAME_RULES.md](GAME_RULES.md) — Luật chơi chính thức, bộ bài 40 lá, tổng hợp & phím tắt
- [TEST_REPORT.md](TEST_REPORT.md) — Báo cáo kiểm thử 53/53 automated tests, đối chiếu TC01–TC30 và danh sách 131 thẻ chờ minh họa
- Thư mục `docs/` — Kiến trúc hệ thống, sơ đồ UML, thiết kế thuật toán & dữ liệu
