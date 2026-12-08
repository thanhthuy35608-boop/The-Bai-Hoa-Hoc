import { useState, type CSSProperties } from 'react';
import type { CardCategory, CardDefinitionDto, CardGraphicTier, CardInstanceViewDto } from '../types/api';
import { audioService } from '../services/audioService';

export function getCategoryColor(cat: CardCategory): string {
  switch (cat) {
    case 'Element':
      return 'var(--cat-element)';
    case 'Compound':
      return 'var(--cat-compound)';
    case 'Spell':
      return 'var(--cat-spell)';
    case 'Trap':
      return 'var(--cat-trap)';
    case 'Balance':
      return 'var(--cat-balance)';
    case 'Challenge':
      return 'var(--cat-challenge)';
  }
}

export function getChemicalClassColor(chemicalClass?: string | null, cat: CardCategory = 'Element'): string {
  const cls = (chemicalClass || '').toLowerCase();
  if (cls.includes('oxit axit')) return 'var(--chem-oxide-acid)';
  if (cls.includes('oxit bazơ')) return 'var(--chem-oxide-base)';
  if (cls.includes('oxit lưỡng tính')) return 'var(--chem-oxide-amphoteric)';
  if (cls.includes('oxit trung tính')) return 'var(--chem-oxide-neutral)';
  if (cls.includes('axit')) return 'var(--chem-acid)';
  if (cls.includes('bazơ')) return 'var(--chem-base)';
  if (cls.includes('muối')) return 'var(--chem-salt)';
  if (cls.includes('hữu cơ')) return 'var(--chem-organic)';
  if (cls.includes('vô cơ khác')) return 'var(--chem-inorganic)';
  return getCategoryColor(cat);
}

export function getTierColor(tier: CardGraphicTier): string {
  switch (tier) {
    case 'Bronze':
      return 'var(--tier-bronze)';
    case 'Silver':
      return 'var(--tier-silver)';
    case 'Gold':
      return 'var(--tier-gold)';
  }
}

export function getTierRoman(tier: CardGraphicTier): string {
  switch (tier) {
    case 'Bronze':
      return 'I';
    case 'Silver':
      return 'II';
    case 'Gold':
      return 'III';
  }
}

function getHandViaColor(cat: CardCategory, formula: string): string {
  if (cat === 'Element' && formula === 'O') return '#ffebb4';
  switch (cat) {
    case 'Element':
      return '#e1f5ff';
    case 'Compound':
      return '#e7d9ff';
    case 'Spell':
      return '#e3f3c4';
    case 'Trap':
      return '#ffd9ef';
    case 'Balance':
      return '#d8f5c5';
    case 'Challenge':
      return '#f4d9ff';
  }
}

/**
 * Hiển thị ảnh minh họa chính thức nếu có; nếu lá đang chờ minh họa (artworkPath rỗng hoặc lỗi tải)
 * sẽ hiển thị biểu tượng hóa học vector sạch sẽ, tuyệt đối không gắn ảnh sai/giả.
 */
export function CardArtBox({
  artworkPath,
  name,
  formula,
  chemicalClass,
  compact = false,
}: {
  artworkPath?: string | null;
  name: string;
  formula: string;
  chemicalClass?: string | null;
  compact?: boolean;
}) {
  const [failed, setFailed] = useState(false);
  const hasRealArt = Boolean(artworkPath && artworkPath.trim().length > 0 && !failed);

  if (hasRealArt) {
    return <img src={artworkPath!} alt={name} loading="lazy" onError={() => setFailed(true)} />;
  }

  return (
    <div className="cc-art-placeholder" title={`${name} (${formula}) — Chờ minh họa chính thức`}>
      <div className="cc-art-ph-formula" style={{ fontSize: compact ? 13 : 20 }}>
        {formula}
      </div>
      {!compact && chemicalClass && <div className="cc-art-ph-class">{chemicalClass}</div>}
      {!compact && <span className="cc-art-ph-tag">Chờ minh họa</span>}
    </div>
  );
}

/**
 * Thẻ chuẩn 5:8 (dùng chung cho Thư viện, Bộ bài, Bộ sưu tập, Modal xem chi tiết).
 * Mặt thẻ gọn gàng: Tên, Ảnh, Công thức, Phân loại chất cụ thể, ATK/DEF, Hiệu ứng, ID/STT.
 * Kiến thức hóa học THCS dài được tách vào CardDetailModal.
 */
export function ChemCardFull({
  card,
  quantityBadge,
  modalSize = false,
  onClick,
}: {
  card: CardDefinitionDto;
  quantityBadge?: number;
  modalSize?: boolean;
  onClick?: () => void;
}) {
  const classColor = getChemicalClassColor(card.chemicalClass, card.category);
  const style = {
    '--accent-color': getCategoryColor(card.category),
    '--class-accent': classColor,
    '--tier-color': getTierColor(card.graphicTier),
  } as CSSProperties;

  const isCombatCard = card.category === 'Element' || card.category === 'Compound';
  const classBadge = card.chemicalClass || card.categoryLabelVi;

  return (
    <div
      className={`chem-card-full ${modalSize ? 'modal-size' : ''}`}
      style={style}
      onClick={onClick}
      role={onClick ? 'button' : undefined}
      tabIndex={onClick ? 0 : undefined}
      onKeyDown={(e) => {
        if (onClick && (e.key === 'Enter' || e.key === ' ')) {
          e.preventDefault();
          onClick();
        }
      }}
    >
      <div className="cc-header">
        <div className="cc-tier-badge" title="Cấp viền đồ họa (không cộng chỉ số)">
          {getTierRoman(card.graphicTier)}
        </div>
        <div className="cc-title">{card.name}</div>
        <div className="cc-formula-box">{card.formula}</div>
      </div>

      <div className="cc-art-frame">
        <CardArtBox
          artworkPath={card.artworkPath}
          name={card.name}
          formula={card.formula}
          chemicalClass={classBadge}
        />
        {quantityBadge !== undefined && quantityBadge > 0 && (
          <span className="cc-qty-pill">×{quantityBadge}</span>
        )}
      </div>

      <div className="cc-stat-bar">
        <span className="cc-cat-label" title={classBadge}>
          {classBadge}
        </span>
        <span className="cc-atkdef">
          {isCombatCard ? `ATK ${card.baseAtk} · DEF ${card.baseDef}` : card.categoryLabelVi}
        </span>
      </div>

      <div className="cc-ivory-box">
        <div className="cc-ivory-head">HIỆU ỨNG TRONG TRẬN</div>
        <div className="cc-ivory-effect">{card.effectText || 'Lá bài cơ bản không có hiệu ứng đặc biệt.'}</div>
      </div>

      <div className="cc-footer">
        <span className="cc-code">{card.cardCode}</span>
        <span className="cc-meta">STT {String(card.sourceCardId).padStart(3, '0')}</span>
      </div>
    </div>
  );
}

/**
 * Thẻ Hợp chất chưa mở khóa (tỷ lệ 5:8 đồng bộ) — chỉ hiển thị Mã thẻ + STT, tuyệt đối không lộ tên/công thức/chỉ số.
 */
export function LockedCompoundCard({
  cardCode,
  sourceCardId,
}: {
  cardCode: string;
  sourceCardId: number;
}) {
  return (
    <div className="locked-compound-card" title="Hợp chất chưa khám phá — Tổng hợp đúng trong trận đấu để mở khóa">
      <div className="locked-card-top">
        <span>{cardCode}</span>
        <span>STT {String(sourceCardId).padStart(3, '0')}</span>
      </div>
      <div className="locked-card-center">
        <div className="locked-padlock">🔒</div>
        <div className="locked-card-label">HỢP CHẤT CHƯA MỞ KHÓA</div>
        <div className="locked-card-hint">
          Tổng hợp thành công trong trận đấu để khám phá công thức, chỉ số &amp; kiến thức!
        </div>
      </div>
      <div className="locked-card-top" style={{ justifyContent: 'center', opacity: 0.75 }}>
        <span>??? · ATK ??? / DEF ???</span>
      </div>
    </div>
  );
}

export function HandMiniCard({
  card,
  selected,
  shortcutIndex,
  discardSuggested = false,
  onClick,
  onInspect,
}: {
  card: CardInstanceViewDto;
  selected: boolean;
  shortcutIndex?: number;
  discardSuggested?: boolean;
  onClick: () => void;
  onInspect?: () => void;
}) {
  const style = {
    '--accent-color': card.category === 'Element' && card.formula === 'O' ? '#ffb64c' : getCategoryColor(card.category),
    '--hand-via': getHandViaColor(card.category, card.formula),
  } as CSSProperties;

  const statLine =
    card.category === 'Element' || card.category === 'Compound'
      ? `A:${card.effectiveAtk} · D:${card.effectiveDef}`
      : card.category === 'Challenge'
      ? '20s · +300 LP'
      : card.category === 'Balance'
      ? 'CÂN BẰNG'
      : card.category === 'Spell'
      ? 'BÀI PHÉP'
      : 'BÀI BẪY (ÚP)';

  const subLine =
    card.category === 'Balance'
      ? 'Bù chỉ số nguyên tử'
      : card.chemicalClass || card.formula;

  return (
    <div
      className={`hand-mini-card ${selected ? 'selected' : ''} ${discardSuggested ? 'discard-suggested' : ''}`}
      style={style}
      onMouseEnter={() => audioService.playSfx('cardHover')}
      onClick={() => {
        audioService.playSfx('cardSelect');
        onClick();
      }}
      onContextMenu={(e) => {
        if (onInspect) {
          e.preventDefault();
          onInspect();
        }
      }}
      title={`${card.name} (${card.formula}) — Phím ${shortcutIndex ?? ''} · Chuột phải / phím I để xem chi tiết`}
    >
      {shortcutIndex !== undefined && shortcutIndex >= 1 && shortcutIndex <= 6 && (
        <span className="hmc-key-badge">{shortcutIndex}</span>
      )}
      <div className="hmc-name">{card.name}</div>
      <div className="hmc-art">
        <CardArtBox
          artworkPath={card.artworkPath}
          name={card.name}
          formula={card.formula}
          chemicalClass={card.chemicalClass}
          compact
        />
        {card.artworkPath && <span className="hmc-symbol">{card.formula}</span>}
      </div>
      <div className="hmc-stats">{statLine}</div>
      <div className="hmc-sub">{subLine}</div>
    </div>
  );
}

export function FieldMonsterCard({
  card,
  selected,
  targetable,
  onClick,
  onInspect,
}: {
  card: CardInstanceViewDto;
  selected: boolean;
  targetable: boolean;
  onClick: () => void;
  onInspect?: () => void;
}) {
  if (card.isFaceDown && card.cardCode === 'HIDDEN') {
    return (
      <div
        className={`field-card face-down-defense ${targetable ? 'targetable' : ''}`}
        onClick={onClick}
        title={targetable ? 'Nhấn để tấn công lá phòng thủ đang úp này!' : 'Lá phòng thủ đang úp (chưa lộ danh tính)'}
      >
        <div className="fc-facedown-frame">
          <span className="fc-facedown-badge">🛡️ THỦ · ÚP</span>
          <img src="/assets/arena/emblem-atom-deck.svg" alt="Bài úp" className="fc-facedown-emblem" />
          <span className="fc-facedown-q">???</span>
          <span className="fc-facedown-sub">Chưa lật bài</span>
        </div>
      </div>
    );
  }

  const classColor = getChemicalClassColor(card.chemicalClass, card.category);
  const style = {
    '--accent-color': getCategoryColor(card.category),
    '--class-accent': classColor,
  } as CSSProperties;

  const defenseHits = card.defenseHitsTaken ?? 0;

  return (
    <div
      className={`field-card ${card.position === 'Defense' ? 'defense-pose' : ''} ${
        card.isFaceDown ? 'own-facedown' : ''
      } ${!card.isFaceDown && defenseHits > 0 ? 'defense-damaged' : ''} ${selected ? 'selected' : ''} ${
        targetable ? 'targetable' : ''
      } ${card.hasAttackedThisTurn || card.cannotAttackNextTurn ? 'exhausted' : ''}`}
      style={style}
      onClick={onClick}
      onContextMenu={(e) => {
        if (onInspect) {
          e.preventDefault();
          onInspect();
        }
      }}
      title={`${card.name} (${card.formula})${card.isFaceDown ? ' [ĐANG ÚP — ĐỐI THỦ KHÔNG THẤY]' : ''}${
        defenseHits > 0 ? ` [LÁ THỦ ĐÃ CHỊU ${defenseHits} ĐÒN — BIẾN MẤT Ở LẦN BỊ TẤN CÔNG THỨ 2]` : ''
      } | ATK ${card.effectiveAtk} / DEF ${card.effectiveDef}${
        card.activeModifiers.length ? ' | ' + card.activeModifiers.join(', ') : ''
      }`}
    >
      <div className="fc-top">
        <span className="fc-formula">{card.formula}</span>
        <span className={`fc-pos-badge ${card.position === 'Attack' ? 'atk' : 'def'}`}>
          {card.position === 'Attack' ? 'CÔNG' : card.isFaceDown ? '🔒ÚP' : defenseHits > 0 ? '🛡1/2' : 'THỦ'}
        </span>
      </div>

      <div className="fc-art">
        <CardArtBox
          artworkPath={card.artworkPath}
          name={card.name}
          formula={card.formula}
          chemicalClass={card.chemicalClass}
          compact
        />
        {card.isFaceDown && <span className="fc-own-hidden-tag">ÚP · THỦ</span>}
        {!card.isFaceDown && defenseHits > 0 && (
          <span className="fc-defense-hit-tag">CHỊU 1 ĐÒN · HỎNG LẦN 2</span>
        )}
      </div>

      {card.activeModifiers.length > 0 && (
        <span className="fc-mod-dot">★{card.activeModifiers.length}</span>
      )}

      <div className="fc-stats">
        <span style={{ color: '#ffb8b5' }}>A:{card.effectiveAtk}</span>
        <span style={{ color: '#a8ecff' }}>D:{card.effectiveDef}</span>
      </div>
    </div>
  );
}
