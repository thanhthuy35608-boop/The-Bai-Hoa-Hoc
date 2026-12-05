# Hướng dẫn Deploy Cloud 24/7 (Thay thế hoàn toàn ngrok)

Dự án đã được đóng gói sẵn **Docker multi-stage (`Dockerfile`)**, **Render Blueprint (`render.yaml`)** và **Railway (`railway.json`)** để chạy ổn định 24/7 với HTTPS cố định, hỗ trợ đầy đủ **ASP.NET Core 10 + SignalR WebSocket + SQLite + React SPA** mà **không cần bật máy cá nhân hay dùng `ngrok`**.

---

## Bước 1 — Đẩy mã nguồn lên GitHub

Mở PowerShell tại thư mục dự án `d:\BTL OOP\HoaHocChienThuat_Nhom2`:

```powershell
cd "d:\BTL OOP\HoaHocChienThuat_Nhom2"
git add .
git commit -m "Ready for cloud deployment (Docker + Render + Railway)"
```

Tạo một repository mới trên [GitHub](https://github.com/new) (ví dụ: `dau-tri-the-bai-hoa-hoc`), sau đó đẩy code lên:

```powershell
git branch -M main
git remote add origin https://github.com/<TEN-GITHUB-CUA-BAN>/dau-tri-the-bai-hoa-hoc.git
git push -u origin main
```

---

## Bước 2A — Deploy miễn phí lên Render.com (Khuyến nghị, 1-click qua `render.yaml`)

1. Đăng nhập [Render.com](https://dashboard.render.com/) bằng tài khoản GitHub.
2. Bấm **New + → Blueprint**.
3. Chọn repository `dau-tri-the-bai-hoa-hoc` vừa đẩy lên → Render tự nhận file `render.yaml` (chọn sẵn khu vực **Singapore** gần Việt Nam, tự sinh `Jwt__Secret` mạnh, kiểm tra `/api/health`).
4. Bấm **Apply** và chờ khoảng 3–5 phút để Docker build lần đầu.
5. Xong! Bạn sẽ nhận được đường dẫn HTTPS cố định dạng:
   - `https://dau-tri-the-bai-hoa-hoc.onrender.com/dau-tri-the-bai-hoa-hoc`

> **Mẹo giữ Render Free thức 24/7 (không ngủ sau 15 phút rảnh):**
> Tạo tài khoản miễn phí tại [UptimeRobot](https://uptimerobot.com/) → thêm 1 monitor HTTP(S) trỏ vào `https://<ten-app>.onrender.com/api/health` với chu kỳ **5 phút/lần**.

---

## Bước 2B — Hoặc Deploy lên Railway.app (Nhanh, có Volume lưu SQLite bền vững)

1. Đăng nhập [Railway.app](https://railway.app/) bằng GitHub.
2. Chọn **New Project → Deploy from GitHub Repo** → chọn `dau-tri-the-bai-hoa-hoc`.
3. Railway tự đọc `Dockerfile` và `railway.json`.
4. Vào tab **Variables** thêm biến:
   - `Jwt__Secret` = chuỗi ngẫu nhiên dài ít nhất 32 ký tự.
5. (Tùy chọn để không mất tài khoản/lịch sử khi redeploy) Vào **Settings → Volumes → Add Volume**, gắn Mount Path = `/app/storage`.
6. Vào **Settings → Networking → Generate Domain** để lấy link HTTPS cố định (`https://<ten-app>.up.railway.app/dau-tri-the-bai-hoa-hoc`).

---

## Lưu ý về dữ liệu SQLite

- Mặc định trên **Render Free tier**, hệ thống tệp container sẽ làm mới sau mỗi lần redeploy/spin-down (phù hợp demo, bảo vệ đồ án, chơi thử ngay không tốn phí).
- Nếu cần lưu danh sách tài khoản, BXH và bản lưu trận vĩnh viễn: dùng **Railway Volume** gắn vào `/app/storage` hoặc nâng cấp **Render Starter + Persistent Disk** (`/app/storage`, đã ghi chú sẵn trong `render.yaml`).
