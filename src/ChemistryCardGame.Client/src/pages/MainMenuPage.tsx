import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import type { ActiveMatchResumeDto, PlayerProfileDto } from '../types/api';
import { api } from '../services/apiClient';
import { audioService } from '../services/audioService';

function modeLabel(mode: string): string {
  switch (mode) {
    case 'QuickMatch':
      return 'Đấu nhanh 1v1 Online';
    case 'PrivateRoom':
      return 'Phòng riêng 1v1';
    case 'PracticeAiHard':
      return 'Thử thách AI';
    default:
      return 'AI Cơ bản';
  }
}

export function MainMenuPage({ profile }: { profile: PlayerProfileDto }) {
  const navigate = useNavigate();
  const [activeMatch, setActiveMatch] = useState<ActiveMatchResumeDto | null>(null);

  useEffect(() => {
    let mounted = true;
    void api
      .getActiveMatch()
      .then((res) => {
        if (mounted) setActiveMatch(res);
      })
      .catch(() => {
        // Bỏ qua nếu không có trận dang dở
      });
    return () => {
      mounted = false;
    };
  }, []);

  const go = (path: string) => {
    audioService.startBgmOnInteraction();
    audioService.playSfx('click');
    navigate(path);
  };

  const winRate = profile.matchesPlayed > 0 ? Math.round((profile.wins / profile.matchesPlayed) * 100) : 0;

  return (
    <div className="home-lab-canvas">
      <div className="page-shell home-shell">
        {/* Banner quay lại trận đấu dang dở (Online & AI) */}
        {activeMatch && (
          <div className="reconnect-banner" role="alert">
            <div>
              <div style={{ fontSize: 12, fontWeight: 800, color: '#ffe680', letterSpacing: '0.06em' }}>
                ⚡ BẠN ĐANG CÓ TRẬN ĐẤU CHƯA KẾT THÚC ({modeLabel(activeMatch.mode).toUpperCase()})
              </div>
              <div style={{ fontSize: 16, fontWeight: 900, marginTop: 4 }}>
                Đang đối đầu: {activeMatch.opponentName} ({activeMatch.opponentRankTier}) · Lượt {activeMatch.turnNumber} ·
                LP {activeMatch.viewerLp.toLocaleString('vi-VN')} – {activeMatch.opponentLp.toLocaleString('vi-VN')}
              </div>
              <div style={{ fontSize: 12.5, color: '#e6f5ff', marginTop: 2 }}>
                {activeMatch.isYourTurn ? '🔥 Đang là lượt của bạn!' : '⏳ Đang là lượt của đối thủ.'}
              </div>
            </div>
            <button
              className="btn btn-gold"
              style={{ padding: '11px 20px', fontSize: 14 }}
              onClick={() => go(`/dau-tri-the-bai-hoa-hoc/tran-dau/${activeMatch.matchId}`)}
            >
              ▶ QUAY LẠI TRẬN ĐẤU
            </button>
          </div>
        )}

        <div className="hero-grid home-hero-grid">
          {/* LEFT GLASS HERO PANEL */}
          <div className="home-glass-panel">
            <div>
              <span className="brand-badge">
                {profile.role === 'Teacher' ? '👩‍🏫 GIÁO VIÊN' : '🎓 HỌC SINH THCS'} · 224 THẺ &amp; 100 CÂU HỎI
              </span>
              <h1 className="home-welcome-title" style={{ marginTop: 10 }}>
                CHÀO MỪNG, {profile.displayName.toUpperCase()}!
              </h1>
              <p className="muted-text" style={{ fontSize: 13.5 }}>
                Sẵn sàng chinh phục phòng thí nghiệm Sci-Fi với bộ bài chiến thuật <strong>40 lá chuẩn</strong> (32
                Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy) và khám phá kho <strong>188 Hợp chất</strong>!
              </p>
            </div>

            <div className="home-stat-grid">
              <div className="home-stat-box">
                <div className="home-stat-val gold">{profile.rating}</div>
                <div className="home-stat-lbl">
                  {profile.rankIcon} {profile.rankTier}
                </div>
              </div>
              <div className="home-stat-box">
                <div className="home-stat-val cyan">{profile.matchesPlayed}</div>
                <div className="home-stat-lbl">TỔNG TRẬN ({winRate}% W)</div>
              </div>
              <div className="home-stat-box">
                <div className="home-stat-val green">{profile.rankedWins}</div>
                <div className="home-stat-lbl">THẮNG ONLINE</div>
              </div>
              <div className="home-stat-box">
                <div className="home-stat-val purple">
                  {profile.unlockedCompoundCount}/{profile.totalCompoundCount || 188}
                </div>
                <div className="home-stat-lbl">HỢP CHẤT ĐÃ MỞ</div>
              </div>
            </div>

            <div className="home-actions-row">
              <button className="btn home-btn-blue" onClick={() => go('/dau-tri-the-bai-hoa-hoc/bo-bai')}>
                📘 Bộ bài 40 lá &amp; Sưu tập
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/huong-dan')}>
                📖 Hướng dẫn chơi
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/xep-hang')}>
                🏆 Bảng xếp hạng &amp; Lịch sử
              </button>
              <button className="btn home-btn-dark" onClick={() => go('/dau-tri-the-bai-hoa-hoc/ho-so')}>
                👤 Hồ sơ &amp; Âm thanh
              </button>
            </div>

            <div className="home-safety-note">
              ⚠ Cấp bậc chỉ dùng để ghép trận và vinh danh thành tích — tuyệt đối không tăng ATK, DEF hay LP. Không tự
              làm thí nghiệm với Na, Cl₂, axit.
            </div>
          </div>

          {/* RIGHT GLASS MODE SELECTOR PANEL */}
          <div className="home-glass-panel home-modes-panel">
            <div>
              <h2 className="home-modes-heading">CHỌN CHẾ ĐỘ THI ĐẤU</h2>
              <p className="home-modes-sub">
                Bàn đấu 5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy · Rút bù đủ 5 lá, mức trần tối đa 6 lá trên tay · Tùy chọn
                thời gian trận &amp; lượt.
              </p>
            </div>

            <div className="mode-cards">
              <button className="home-mode-card neon-cyan" onClick={() => go('/dau-tri-the-bai-hoa-hoc/dau-nhanh')}>
                <div>
                  <div className="home-mode-title cyan">⚡ ĐẤU NHANH 1V1 ONLINE (XẾP HẠNG)</div>
                  <div className="home-mode-desc">
                    Ghép trận theo Rating/Rank, cố định 60s/lượt, tính điểm Elo &amp; BXH thật, tự tổng hợp không gợi ý.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>

              <button className="home-mode-card neon-purple" onClick={() => go('/dau-tri-the-bai-hoa-hoc/phong-rieng')}>
                <div>
                  <div className="home-mode-title purple">🔑 PHÒNG RIÊNG (MÃ PHÒNG 6 KÝ TỰ)</div>
                  <div className="home-mode-desc">
                    Tạo phòng, tùy chọn đồng hồ trận/lượt, chọn bộ bài 40 lá và thi đấu trực tuyến với bạn bè.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>

              <button className="home-mode-card neon-green" onClick={() => go('/dau-tri-the-bai-hoa-hoc/luyen-ai')}>
                <div>
                  <div className="home-mode-title green">🤖 LUYỆN TẬP VỚI AI (CƠ BẢN / THỬ THÁCH)</div>
                  <div className="home-mode-desc">
                    AI Cơ bản có gợi ý tổng hợp cho người mới; Thử thách AI tắt gợi ý — không ảnh hưởng Elo Online.
                  </div>
                </div>
                <span className="home-mode-arrow">→</span>
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
