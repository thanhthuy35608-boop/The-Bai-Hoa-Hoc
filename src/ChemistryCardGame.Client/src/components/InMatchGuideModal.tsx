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
            <strong style={{ color: 'var(--cat-element)' }}>1. Cấu trúc bộ bài, phát bài &amp; sân đấu:</strong> Bộ bài thi đấu gồm{' '}
            <strong>40 lá chuẩn (32 Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy)</strong>. Mỗi bên khởi đầu <strong>5 lá</strong>,{' '}
            <strong>rút bù tức thì về đủ 5 lá</strong> khi thiếu trong lượt và{' '}
            <strong>được phát thêm +1 lá bài sau mỗi lượt đánh</strong>.{' '}
            <strong>Mức trần tay bài là 6 lá (Max = 6):</strong> nếu lá phát cuối lượt, kỹ năng, hiệu ứng Công – Thủ hoặc
            phần thưởng khiến số bài <strong>&gt; 6 lá</strong>, hệ thống kích hoạt ngay{' '}
            <strong>pha Bỏ bài thừa (Discard Phase)</strong> — bắt buộc chọn bỏ vào Mộ hoặc xác nhận lá cũ nhất được hệ
            thống đề xuất cho đến khi còn <strong>6 lá</strong>. Sân đấu gồm{' '}
            <strong>5 ô Nguyên tố/Hợp chất</strong> và <strong>2 ô Phép/Bẫy</strong>; Đấu nhanh 1v1 cố định <strong>60s/lượt</strong>.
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
            <strong style={{ color: 'var(--hud-rank-gold)' }}>3. Quy tắc Công – Thủ &amp; Giao chiến:</strong>
            <br />• Đặt mới ở <strong>Thế Thủ</strong>: lá bài được đặt <strong>úp</strong> (đối thủ không thấy). Đổi{' '}
            <strong>Công → Thủ</strong>: giữ ngửa; đổi <strong>Thủ (úp) → Công</strong>: lật ngửa.
            <br />• <strong>Thẻ bài tấn công KHÔNG bị hủy:</strong> Sau khi tấn công (kể cả đánh trực tiếp hay đánh vào
            bài đối thủ), thẻ bài của người tấn công vẫn giữ lại trên sân; riêng lá đối thủ ở <strong>Thế Công</strong>{' '}
            sau khi bị tấn công sẽ biến mất khỏi sân (vẫn tính chênh lệch LP bình thường).
            <br />• <strong>Đặc quyền lá Thế Thủ:</strong> Ở <strong>lần đầu bị tấn công</strong>, nếu{' '}
            <code>DEF &gt; ATK</code> đối thủ thì <strong>hiện lá bài</strong> và giữ lại trên sân (đối thủ chịu phản{' '}
            <code>DEF − ATK</code> LP); lá thủ sẽ <strong>biến mất ở lần bị tấn công thứ 2</strong>. Nếu{' '}
            <code>ATK ≥ DEF</code> thì lá thủ biến mất ngay (<code>ATK &gt; DEF</code> trừ thêm{' '}
            <code>ATK − DEF</code> LP). Tấn công tối đa <strong>1 lần / lượt</strong> (từ Lượt 2).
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
