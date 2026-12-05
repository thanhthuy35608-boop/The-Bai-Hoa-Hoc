export function InMatchGuideModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  if (!open) return null;

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 740 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3 className="section-title" style={{ color: 'var(--cat-element)' }}>
            📖 HƯỚNG DẪN NHANH TRONG TRẬN (KHÔNG MẤT TRẠNG THÁI)
          </h3>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng (Esc)
          </button>
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, fontSize: 13, lineHeight: 1.6 }}>
          <div className="lab-panel" style={{ padding: 12 }}>
            <strong style={{ color: 'var(--cat-element)' }}>1. Cấu trúc bộ bài &amp; sân đấu:</strong> Bộ bài thi đấu gồm{' '}
            <strong>40 lá chuẩn (32 Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy)</strong>. Mỗi bên có{' '}
            <strong>5 ô Nguyên tố/Hợp chất</strong> và <strong>2 ô Phép/Bẫy</strong>. Tay bài tối đa{' '}
            <strong>6 lá</strong> (vượt 6 lá cần chọn bỏ bớt).
          </div>

          <div className="lab-panel" style={{ padding: 12 }}>
            <strong style={{ color: 'var(--cat-compound)' }}>2. Tổng hợp Hợp chất (Chọn nguyên liệu trước):</strong> Bấm{' '}
            <strong>TỔNG HỢP</strong> (<kbd>S</kbd>) → chọn các lá Nguyên tố trên tay/sân (kèm <code>CB-∞</code> nếu
            cần) → bấm <strong>Kiểm tra nguyên liệu</strong> → chọn chất hợp lệ để triệu hồi. Ví dụ: <code>H + O</code>{' '}
            → <code>H₂O</code>; <code>Fe + O</code> → chọn <code>FeO</code> hoặc <code>Fe₂O₃</code>;{' '}
            <code>Fe + O + CB-∞</code> → <code>Fe₃O₄</code>. Tổng hợp thành công lần đầu sẽ{' '}
            <strong>mở khóa vĩnh viễn</strong> hợp chất trong Bộ sưu tập!
          </div>

          <div className="lab-panel" style={{ padding: 12 }}>
            <strong style={{ color: 'var(--hud-rank-gold)' }}>3. Quy tắc Công – Thủ chuẩn:</strong>
            <br />• Đặt mới ở <strong>Thế Thủ</strong>: lá bài được đặt <strong>úp</strong> (đối thủ không thấy).
            <br />• Đổi <strong>Công → Thủ</strong>: giữ <strong>ngửa</strong>. Đổi <strong>Thủ (úp) → Công</strong>:
            lật <strong>ngửa</strong>.
            <br />• <strong>ATK &gt; DEF</strong>: hủy bài thủ, chủ bài thủ mất <code>ATK − DEF</code> LP.
            <br />• <strong>ATK &lt; DEF</strong>: lật bài thủ (nếu đang úp), không hủy ai, chủ bài công bị phản{' '}
            <code>DEF − ATK</code> LP.
            <br />• <strong>ATK = DEF</strong>: không hủy bài thủ, 0 sát thương. Tấn công tối đa{' '}
            <strong>1 lần / lượt</strong> (từ Lượt 2).
          </div>

          <div className="lab-panel" style={{ padding: 12 }}>
            <strong style={{ color: 'var(--cat-spell)' }}>4. Thử Thách Hóa Học &amp; Phím tắt:</strong> Bấm thẻ{' '}
            <strong>Thử Thách</strong> (5 lần/trận, 100 câu hỏi THCS, 20 giây) — trả lời đúng nhận <strong>+300 LP</strong>.
            Phím tắt: <kbd>1</kbd>–<kbd>6</kbd> chọn bài, <kbd>S</kbd> Tổng hợp, <kbd>A</kbd> Công, <kbd>D</kbd> Thủ,{' '}
            <kbd>E</kbd> Kết lượt, <kbd>I</kbd> Xem chi tiết, <kbd>M</kbd> Tắt/bật tiếng.
          </div>
        </div>
      </div>
    </div>
  );
}
