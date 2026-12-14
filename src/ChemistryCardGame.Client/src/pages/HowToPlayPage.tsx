import { useNavigate } from 'react-router-dom';
import { audioService } from '../services/audioService';

export function HowToPlayPage() {
  const navigate = useNavigate();

  const go = (path: string) => {
    audioService.playSfx('click');
    navigate(path);
  };

  return (
    <div className="page-shell">
      {/* HEADER */}
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="lab-panel-header">
          <div>
            <span className="brand-badge">HƯỚNG DẪN DÀNH CHO HỌC SINH THCS · 224 THẺ &amp; 100 CÂU HỎI</span>
            <h1 className="section-title" style={{ fontSize: 25, marginTop: 8 }}>
              📖 CÁCH CHƠI HÓA HỌC CHIẾN THUẬT (MIND DUEL)
            </h1>
            <p className="muted-text" style={{ marginTop: 6, fontSize: 13.5 }}>
              Nắm vững toàn bộ luật chơi chỉ trong 3 phút: bộ bài 40 lá chuẩn, bàn đấu 5×2, tổng hợp chọn nguyên liệu
              trước, công–thủ chuẩn, mở khóa 188 hợp chất và phím tắt thao tác nhanh.
            </p>
          </div>
          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
            <button className="btn btn-primary" onClick={() => go('/dau-tri-the-bai-hoa-hoc/luyen-ai')}>
              🤖 Tập với AI Cơ bản ngay
            </button>
            <button className="btn btn-ghost" onClick={() => go('/dau-tri-the-bai-hoa-hoc/bo-bai')}>
              🃏 Xem Bộ bài &amp; Sưu tập
            </button>
          </div>
        </div>

        <div className="stat-grid" style={{ marginTop: 12 }}>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>4.000 LP</div>
            <div className="stat-label">1. Mục tiêu: Đưa LP đối thủ về 0</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-element)' }}>40 Lá</div>
            <div className="stat-label">2. Bộ bài: 32 Nguyên tố · 5 Phép · 3 Bẫy</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--cat-compound)' }}>5 Ô + 2 Ô</div>
            <div className="stat-label">6. Bàn đấu: 5 Chiến đấu + 2 Phép/Bẫy</div>
          </div>
          <div className="stat-tile">
            <div className="stat-value" style={{ color: 'var(--hud-rank-gold)' }}>Max 6 Lá</div>
            <div className="stat-label">11. Rút bù 5 · +1 cuối lượt · Trần 6 lá</div>
          </div>
        </div>
      </div>

      {/* PHẦN 1-5: CẤU TRÚC, LOẠI THẺ, CHUẨN BỊ & TRÌNH TỰ LƯỢT */}
      <div className="two-col-grid" style={{ marginBottom: 18 }}>
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-element)', marginBottom: 10 }}>
            1–3. Bộ bài 40 lá &amp; Các loại thẻ bài
          </h2>
          <ul style={{ margin: 0, paddingLeft: 18, lineHeight: 1.75, fontSize: 13.5, color: '#e2f1ff' }}>
            <li>
              <strong>Bộ bài thi đấu 40 lá chuẩn:</strong> Luôn gồm đúng <strong>32 Nguyên tố + 5 Bài Phép (gồm CB-∞) + 3 Bài Bẫy</strong>. Không đưa Hợp chất vào bộ bài 40 lá; bạn có thể dùng bộ chuẩn có sẵn hoặc tự xây bộ bài riêng.
            </li>
            <li>
              <strong>Thẻ Nguyên tố (25 loại):</strong> Kim loại (Na, Fe, Cu, Al, Mg, Zn, Ag...) và Phi kim (H, O, C, S, Cl, N...). Dùng để chiến đấu hoặc làm nguyên liệu Tổng hợp.
            </li>
            <li>
              <strong>Thẻ Hợp chất (188 loại):</strong> Phân loại cụ thể thành <em>Oxit axit, Oxit bazơ, Oxit lưỡng tính, Oxit trung tính, Axit, Bazơ, Muối, Hợp chất hữu cơ, Hợp chất vô cơ khác</em> — triệu hồi bằng cách tổng hợp từ Nguyên tố!
            </li>
            <li>
              <strong>Phép, Cân Bằng (CB-∞), Bẫy &amp; Thử Thách:</strong> Bài Phép tạo hiệu ứng tức thời; <code>CB-∞</code> hỗ trợ cân bằng chỉ số nguyên tử khi tổng hợp chất phức tạp; Bài Bẫy úp sẵn tự lật phản đòn; <strong>Thẻ Thử Thách</strong> cố định (5 lần/trận, 100 câu hỏi THCS, đúng +300 LP).
            </li>
          </ul>
        </div>

        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--hud-rank-gold)', marginBottom: 10 }}>
            4–6. Chuẩn bị trận, Trình tự lượt &amp; Bàn đấu
          </h2>
          <ol style={{ margin: 0, paddingLeft: 18, lineHeight: 1.75, fontSize: 13.5, color: '#e2f1ff' }}>
            <li>
              <strong>Chuẩn bị đầu trận:</strong> Mỗi bên có <strong>4.000 LP</strong> (hồi tối đa 5.000 LP), rút 5 lá đầu tiên. <strong>Đấu nhanh 1v1 Online cố định 60 giây/lượt</strong>; Phòng riêng &amp; Luyện AI cho tùy chọn tổng giờ trận (<em>Không giới hạn / 15 / 20 / 30 phút</em>) và thời gian lượt (<em>30–120s, mặc định 60s</em>).
            </li>
            <li>
              <strong>Bước 1 — Pha Hành động:</strong> Đặt tối đa <strong>1 Nguyên tố</strong> vào 5 ô chiến đấu; dùng <strong>1 Bài Phép</strong> hoặc úp <strong>1 Bài Bẫy</strong> vào 2 ô Phép/Bẫy; Tổng hợp Hợp chất; hoặc bấm thẻ Thử Thách. (Nếu kỹ năng, hiệu ứng Công – Thủ hoặc phần thưởng khiến tay bài <strong>&gt; 6 lá</strong>, hệ thống kích hoạt <strong>pha Bỏ bài thừa</strong>, bắt buộc chọn bỏ cho đến khi còn đúng 6 lá.)
            </li>
            <li>
              <strong>Bước 2 — Pha Chiến đấu (từ Lượt 2):</strong> Người đi trước không tấn công ở Lượt 1. Từ Lượt 2, tấn công tối đa <strong>1 lần / lượt</strong>.
            </li>
            <li>
              <strong>Bước 3 — Rút bù 5 lá, Phát +1 lá cuối lượt &amp; Bỏ bài thừa:</strong> Trong lượt, ngay khi tay &lt; 5 lá hệ thống tự động rút bù về đủ <strong>5 lá</strong>. Khi bấm <strong>Kết lượt</strong> (sau mỗi lượt đánh), hệ thống <strong>phát thêm +1 lá bài</strong> từ Bộ bài chính — nếu tay vượt quá <strong>6 lá</strong>, pha <strong>Bỏ bài thừa</strong> kích hoạt ngay lập tức (chọn bỏ vào Mộ hoặc xác nhận lá cũ nhất được hệ thống đề xuất) trước khi chuyển lượt!
            </li>
          </ol>
        </div>
      </div>

      {/* PHẦN 7-10: CÔNG THỦ, PHÉP BẪY, TỔNG HỢP & MỞ KHÓA */}
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <h2 className="section-title" style={{ color: 'var(--cat-spell)', marginBottom: 14 }}>
          7–10. Quy tắc Công–Thủ, Phép/Bẫy, Tổng hợp &amp; Mở khóa Hợp chất
        </h2>
        <div className="two-col-grid">
          <div className="guide-example-card">
            <div className="guide-ex-badge amber">7. QUY TẮC CÔNG – THỦ CHUẨN</div>
            <h3 className="guide-ex-title">Đặt úp, Đổi thế &amp; So sánh ATK – DEF</h3>
            <p className="guide-ex-body">
              • Đặt mới ở <strong>Thế Thủ</strong>: lá bài <strong>úp xuống</strong> (đối thủ chỉ thấy <code>???</code>).
              Đổi <strong>Công → Thủ</strong>: giữ ngửa; đổi <strong>Thủ (úp) → Công</strong>: lật ngửa.
              <br />• <strong>Thẻ bài tấn công KHÔNG bị hủy:</strong> Lá bài sau khi được sử dụng để{' '}
              <strong>tấn công</strong> (kể cả đánh trực tiếp) vẫn giữ lại trên sân; còn lá bài đối thủ bị tấn công ở{' '}
              <strong>Thế Công</strong> sẽ <strong>biến mất</strong> khỏi sân (vẫn tính chênh lệch LP).
              <br />• <strong>Lá Thế Thủ — Lần đầu bị tấn công:</strong> Nếu <strong>DEF &gt; ATK</strong> thì{' '}
              <strong>hiện lá bài</strong> trên sân (đối thủ chịu phản <code>DEF − ATK</code> LP và thẻ tấn công không bị
              hủy); nếu <strong>ATK ≥ DEF</strong> thì lá thủ biến mất (<code>ATK &gt; DEF</code> trừ thêm{' '}
              <code>ATK − DEF</code> LP).
              <br />• <strong>Lá Thế Thủ — Lần bị tấn công thứ 2:</strong> Lá thủ luôn <strong>biến mất</strong> sau
              giao chiến (vẫn tính chênh lệch LP bình thường).
            </p>
          </div>

          <div className="guide-example-card">
            <div className="guide-ex-badge cyan">8. BÀI PHÉP &amp; BÀI BẪY (2 Ô CHUNG)</div>
            <h3 className="guide-ex-title">Hiệu ứng hóa học trực tiếp trên sân</h3>
            <p className="guide-ex-body">
              • <strong>Bài Phép:</strong> <code>Đun nóng (t°)</code> (+200 ATK &amp; mở điều kiện nhiệt), <code>Axit loãng</code> (tác dụng kim loại trước H: Mg, Al, Zn, Fe), <code>Điện phân</code> (tách hợp chất trả nguyên liệu), <code>Quỳ tím</code> (soi bài úp), <code>Sơn bảo vệ</code> (bảo vệ Fe khỏi gỉ).
              <br />• <strong>Bài Bẫy:</strong> Úp trước ở 2 ô Phép/Bẫy (<code>Trung hòa</code>, <code>Ngăn gỉ</code>, <code>Kết tủa</code>, <code>Bảo toàn nguyên tử</code>) và tự kích hoạt khi điều kiện xảy ra!
            </p>
          </div>

          <div className="guide-example-card">
            <div className="guide-ex-badge purple">9. TỔNG HỢP CHỌN NGUYÊN LIỆU TRƯỚC</div>
            <h3 className="guide-ex-title">Nhiều sản phẩm hợp lệ &amp; Khác biệt chế độ chơi</h3>
            <p className="guide-ex-body">
              • Chọn nguyên tố trên tay/sân (kèm <code>CB-∞</code> nếu chất phức tạp) → bấm <strong>Kiểm tra nguyên liệu</strong>:
              <br />— <code>H + O</code> → <strong>Nước (H₂O)</strong>.
              <br />— <code>Fe + O</code> → Hệ thống hiện cả <strong>FeO</strong> và <strong>Fe₂O₃</strong> để bạn chọn!
              <br />— <code>Fe + O + CB-∞</code> → <strong>Fe₃O₄</strong>.
              <br />• <strong>AI Cơ bản:</strong> có hộp gợi ý công thức cho người mới. <strong>Thử thách AI &amp; Online:</strong> tắt gợi ý tự động để rèn kiến thức thật!
            </p>
          </div>

          <div className="guide-example-card">
            <div className="guide-ex-badge green">10–12. MỞ KHÓA 188 CHẤT · MỨC TRẦN 6 LÁ TAY · THẮNG THUA</div>
            <h3 className="guide-ex-title">Khám phá Bộ sưu tập &amp; Điều kiện chiến thắng</h3>
            <p className="guide-ex-body">
              • <strong>Mở khóa Hợp chất:</strong> 188 hợp chất ban đầu ở trạng thái khóa bí ẩn. Tổng hợp đúng lần đầu tiên sẽ <strong>mở khóa vĩnh viễn</strong> vào Bộ sưu tập!
              <br />• <strong>Rút bù 5 lá, +1 lá cuối lượt &amp; Mức trần 6 lá (Max = 6):</strong> Trong lượt luôn rút bù về đủ <strong>5 lá</strong> khi thiếu; <strong>sau mỗi lượt đánh được phát thêm +1 lá bài</strong>. Bất kỳ khi nào lá phát cuối lượt, <strong>kỹ năng</strong> (<em>Điện phân</em>, <em>NaCl</em>...), <strong>hiệu ứng Công – Thủ</strong> hoặc <strong>phần thưởng</strong> khiến số bài <strong>&gt; 6 lá</strong>, hệ thống kích hoạt ngay <strong>pha Bỏ bài thừa (Discard Phase)</strong>: người chơi bắt buộc chọn bỏ vào Mộ hoặc xác nhận <strong>lá cũ nhất do hệ thống đề xuất</strong> (viền vàng) cho đến khi còn <strong>6 lá</strong> (chỉ tự bỏ khi hết giờ lượt).
              <br />• <strong>Thắng / Thua / Xếp hạng:</strong> Hạ LP đối thủ về 0 là thắng ngay; nếu hết giờ hoặc hết bộ bài thì so LP cao hơn. Elo BXH chỉ tính ở chế độ Online (Đồng III → Giáo Sư).
            </p>
          </div>
        </div>
      </div>

      {/* PHẦN 13: BẢNG PHÍM TẮT ĐẦY ĐỦ */}
      <div className="lab-panel">
        <h2 className="section-title" style={{ color: 'var(--cat-element)', marginBottom: 12 }}>
          13. Hệ thống Phím tắt Chiến thuật Trong Trận
        </h2>
        <div className="three-col-grid">
          {[
            ['1 – 6', 'Chọn lá bài số 1 đến 6 trên tay (1–9 khi bỏ bài thừa)'],
            ['S', 'Mở khung Tổng hợp Hợp chất'],
            ['A', 'Chọn Thế Công / Tấn công ngay (1 lần nhấn)'],
            ['D', 'Chọn Thế Thủ (Úp) / Đổi thế Công ↔ Thủ'],
            ['I', 'Xem chi tiết & Kiến thức THCS lá đang chọn'],
            ['Enter', 'Xác nhận đặt bài / hành động đang chọn'],
            ['E', 'Kết thúc lượt ngay lập tức (1 lần nhấn)'],
            ['Esc', 'Hủy chọn / Đóng khung hiện tại'],
            ['M', 'Tắt / Bật toàn bộ âm thanh (Master Mute)'],
          ].map(([k, desc]) => (
            <div
              key={k}
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: 10,
                padding: '9px 12px',
                borderRadius: 8,
                background: 'rgba(11, 29, 59, 0.85)',
                border: '1px solid rgba(92, 212, 255, 0.25)',
                fontSize: 13,
              }}
            >
              <kbd>{k}</kbd>
              <span>{desc}</span>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}
