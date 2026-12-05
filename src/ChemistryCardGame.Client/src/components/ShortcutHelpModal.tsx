export function ShortcutHelpModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  if (!open) return null;

  const rows = [
    { key: '1 – 6', desc: 'Chọn nhanh lá bài số 1 đến số 6 trên tay' },
    { key: 'A', desc: 'Chuyển thế đặt bài sang Thế Công hoặc mở Tấn công khi đang chọn thẻ trên sân' },
    { key: 'D', desc: 'Chuyển thế đặt bài sang Thế Thủ (Úp) hoặc Đổi thế Công ↔ Thủ cho thẻ đang chọn trên sân' },
    { key: 'S', desc: 'Mở khung Tổng hợp Hợp chất' },
    { key: 'I', desc: 'Xem chi tiết & kiến thức THCS của lá bài đang chọn' },
    { key: 'Enter', desc: 'Xác nhận đặt lá đang chọn / kích hoạt hành động hiện tại' },
    { key: 'E', desc: 'Kết thúc lượt (nhấn lần 1 để xác nhận, lần 2 hoặc Enter để kết thúc — tránh bấm nhầm)' },
    { key: 'Esc', desc: 'Hủy chọn lá bài / hủy mục tiêu / đóng cửa sổ đang mở' },
    { key: 'M', desc: 'Tắt tiếng / Bật tiếng toàn bộ âm thanh (Master Mute)' },
  ];

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 580 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3 className="section-title" style={{ color: 'var(--cat-element)' }}>
            ⌨️ PHÍM TẮT CHIẾN THUẬT TRONG TRẬN
          </h3>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng (Esc)
          </button>
        </div>

        <p className="muted-text" style={{ marginBottom: 12 }}>
          Phím tắt tự động tạm ngưng khi bạn đang nhập chữ trong ô tìm kiếm / biểu mẫu và gọi đúng cùng luồng xử lý như
          khi bấm chuột.
        </p>

        <table className="data-table">
          <thead>
            <tr>
              <th style={{ width: 110 }}>Phím</th>
              <th>Chức năng</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.key}>
                <td>
                  <kbd>{r.key}</kbd>
                </td>
                <td>{r.desc}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
