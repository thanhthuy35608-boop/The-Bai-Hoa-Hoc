import { useEffect } from 'react';
import type { CombatClashDto } from '../types/api';
import { CardArtBox } from './ChemCard';

/**
 * Banner thông báo giao chiến gọn, dạng thanh trượt phía trên sân đấu (tự đóng sau 5 giây
 * hoặc đóng ngay khi người chơi thao tác / bấm vào).
 */
export function CombatClashOverlay({
  clash,
  onClose,
}: {
  clash: CombatClashDto | null;
  onClose: () => void;
}) {
  useEffect(() => {
    if (!clash) return;
    const t = window.setTimeout(() => {
      onClose();
    }, 5000);
    return () => window.clearTimeout(t);
  }, [clash, onClose]);

  if (!clash) return null;

  const isRebound = clash.damageToAttackerLp > 0 && clash.damageToDefenderLp === 0;
  const dmgBadge =
    clash.damageToDefenderLp > 0
      ? `-${clash.damageToDefenderLp.toLocaleString('vi-VN')} LP (${clash.defenderPlayerName})`
      : clash.damageToAttackerLp > 0
      ? `PHẢN -${clash.damageToAttackerLp.toLocaleString('vi-VN')} LP (${clash.attackerPlayerName})`
      : clash.defenderDestroyed
      ? 'HÒA · LÁ BỊ ĐÁNH RỜI SÂN'
      : 'CHẶN THÀNH CÔNG · 0 LP';

  return (
    <div className="clash-banner-anchor" role="status" aria-live="polite">
      <div
        key={clash.eventId}
        className={`clash-compact-bar ${isRebound ? 'rebound' : ''}`}
        onClick={onClose}
        title="Tự đóng sau 5s hoặc nhấn để đóng ngay"
      >
        {/* Bên tấn công */}
        <div className="clash-mini-side">
          <div className={`clash-mini-card ${clash.attackerDestroyed ? 'shattered' : ''}`}>
            <CardArtBox
              artworkPath={clash.attackerCard.artworkPath}
              name={clash.attackerCard.name}
              formula={clash.attackerCard.formula}
              compact
            />
          </div>
          <div className="clash-mini-meta">
            <span className="clash-mini-formula">{clash.attackerCard.formula}</span>
            <span className="clash-mini-stat">
              {clash.attackerCard.statLabel} {clash.attackerCard.effectiveStat}
            </span>
          </div>
        </div>

        {/* Nội dung chính giữa */}
        <div className="clash-compact-center">
          <div className="clash-compact-headline">⚔ {clash.headlineVi}</div>
          <div className={`clash-compact-dmg ${isRebound ? 'rebound' : ''}`}>{dmgBadge}</div>
          <div className="clash-compact-summary">{clash.summaryVi}</div>
        </div>

        {/* Bên phòng thủ */}
        <div className="clash-mini-side" style={{ justifyContent: 'flex-end' }}>
          <div className="clash-mini-meta" style={{ textAlign: 'right' }}>
            <span className="clash-mini-formula">
              {clash.defenderCard.isPlayerAvatar ? clash.defenderCard.name : clash.defenderCard.formula}
            </span>
            <span className="clash-mini-stat" style={{ color: '#9ee7ff' }}>
              {clash.defenderCard.isPlayerAvatar
                ? 'Trực tiếp'
                : `${clash.defenderCard.statLabel} ${clash.defenderCard.effectiveStat}`}
            </span>
          </div>
          <div className={`clash-mini-card defender ${clash.defenderDestroyed ? 'shattered' : ''}`}>
            <CardArtBox
              artworkPath={clash.defenderCard.artworkPath}
              name={clash.defenderCard.name}
              formula={clash.defenderCard.isPlayerAvatar ? 'LP' : clash.defenderCard.formula}
              compact
            />
          </div>
        </div>

        <div key={`bar-${clash.eventId}`} className="clash-timer-bar" />
      </div>
    </div>
  );
}
