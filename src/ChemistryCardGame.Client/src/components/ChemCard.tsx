import { useState, type CSSProperties } from 'react';
import type { CardCategory, CardDefinitionDto, CardGraphicTier, CardInstanceViewDto } from '../types/api';
import { audioService } from '../services/audioService';

interface CardFamilyTheme {
  familyColor: string;
  shellBg: string;
  formulaBorder: string;
  inkAccent: string;
}

export function getCardFamilyTheme(cat: CardCategory): CardFamilyTheme {
  switch (cat) {
    case 'Element':
      return {
        familyColor: 'var(--card-family-element)',
        shellBg: 'var(--card-shell-element)',
        formulaBorder: 'var(--card-formula-border-element)',
        inkAccent: 'var(--card-ink-element)',
      };
    case 'Compound':
      return {
        familyColor: 'var(--card-family-compound)',
        shellBg: 'var(--card-shell-compound)',
        formulaBorder: 'var(--card-formula-border-compound)',
        inkAccent: 'var(--card-ink-compound)',
      };
    case 'Spell':
      return {
        familyColor: 'var(--card-family-spell)',
        shellBg: 'var(--card-shell-spell)',
        formulaBorder: 'var(--card-formula-border-spell)',
        inkAccent: 'var(--card-ink-spell)',
      };
    case 'Trap':
      return {
        familyColor: 'var(--card-family-trap)',
        shellBg: 'var(--card-shell-trap)',
        formulaBorder: 'var(--card-formula-border-trap)',
        inkAccent: 'var(--card-ink-trap)',
      };
    case 'Balance':
      return {
        familyColor: 'var(--card-family-balance)',
        shellBg: 'var(--card-shell-balance)',
        formulaBorder: 'var(--card-formula-border-balance)',
        inkAccent: 'var(--card-ink-balance)',
      };
    case 'Challenge':
      return {
        familyColor: 'var(--card-family-challenge)',
        shellBg: 'var(--card-shell-challenge)',
        formulaBorder: 'var(--card-formula-border-challenge)',
        inkAccent: 'var(--card-ink-challenge)',
      };
  }
}

function getCardFamilyLabelVi(cat: CardCategory): string {
  switch (cat) {
    case 'Element':
      return 'NGUYÊN TỐ';
    case 'Compound':
      return 'HỢP CHẤT';
    case 'Spell':
      return 'PHÉP';
    case 'Trap':
      return 'BẪY';
    case 'Balance':
      return 'CÂN BẰNG';
    case 'Challenge':
      return 'THỬ THÁCH';
  }
}

export function getCategoryColor(cat: CardCategory): string {
  return getCardFamilyTheme(cat).familyColor;
}

/**
 * Màu viền ảnh / dải nhấn phân nhóm theo Bộ nhận diện V3 (Figma 271:61–78 & 224:229):
 * - Hợp chất giữ viền ngoài tím (#9b87e8) và dùng màu phân nhóm cho viền khung minh họa.
 * - Các họ thẻ khác dùng màu họ thẻ.
 */
export function getChemicalClassColor(chemicalClass?: string | null, cat: CardCategory = 'Element'): string {
  if (cat !== 'Compound') {
    return getCategoryColor(cat);
  }
  const cls = (chemicalClass || '').toLowerCase();
  if (cls.includes('oxit bazơ') || cls.includes('bazơ')) return 'var(--card-subtype-base)';
  if (cls.includes('oxit')) return 'var(--card-subtype-oxide)';
  if (cls.includes('axit')) return 'var(--card-subtype-acid)';
  if (cls.includes('muối')) return 'var(--card-subtype-salt)';
  if (cls.includes('hữu cơ')) return 'var(--card-subtype-organic)';
  if (cls.includes('vô cơ khác')) return 'var(--card-subtype-inorganic)';
  return getCategoryColor(cat);
}

export function getTierColor(tier: CardGraphicTier | string): string {
  switch (tier) {
    case 'Bronze':
    case 'I':
      return 'var(--card-tier-bronze)';
    case 'Silver':
    case 'II':
      return 'var(--card-tier-silver)';
    case 'Gold':
    case 'III':
      return 'var(--card-tier-gold)';
    default:
      return 'var(--card-tier-bronze)';
  }
}

export function getTierRoman(tier: CardGraphicTier | string): string {
  switch (tier) {
    case 'Bronze':
    case 'I':
      return 'I';
    case 'Silver':
    case 'II':
      return 'II';
    case 'Gold':
    case 'III':
      return 'III';
    default:
      return 'I';
  }
}

function getCardCssVars(
  category: CardCategory,
  chemicalClass?: string | null,
  graphicTier?: CardGraphicTier
): CSSProperties {
  const theme = getCardFamilyTheme(category);
  const artBorder = getChemicalClassColor(chemicalClass, category);
  return {
    '--card-family-color': theme.familyColor,
    '--card-shell-bg': theme.shellBg,
    '--card-formula-border': theme.formulaBorder,
    '--card-ink-accent': theme.inkAccent,
    '--card-art-border': artBorder,
    '--accent-color': theme.familyColor,
    '--class-accent': artBorder,
    ...(graphicTier ? { '--tier-color': getTierColor(graphicTier) } : {}),
  } as CSSProperties;
}

/**
 * Hiển thị ảnh minh họa chính thức nếu có; nếu lá đang chờ minh họa (artworkPath rỗng hoặc lỗi tải)
 * sẽ hiển thị biểu tượng hóa học vector sạch sẽ đồng bộ khung V3.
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
    return <img src={artworkPath!} alt={name} loading="lazy" decoding="async" onError={() => setFailed(true)} />;
  }

  return (
    <div className="cc-art-placeholder" title={`${name} (${formula}) — Đang cập nhật minh họa chính thức`}>
      <svg className="cc-art-ph-orbit" viewBox="0 0 120 120" aria-hidden="true">
        <ellipse cx="60" cy="60" rx="46" ry="18" fill="none" stroke="currentColor" strokeWidth="1.6" opacity="0.28" transform="rotate(-24 60 60)" />
        <ellipse cx="60" cy="60" rx="46" ry="18" fill="none" stroke="currentColor" strokeWidth="1.6" opacity="0.28" transform="rotate(24 60 60)" />
        <ellipse cx="60" cy="60" rx="46" ry="18" fill="none" stroke="currentColor" strokeWidth="1.4" opacity="0.2" transform="rotate(90 60 60)" />
      </svg>
      <div className="cc-art-ph-formula" style={{ fontSize: compact ? 12.5 : 22 }}>
        {formula}
      </div>
      {!compact && chemicalClass && <div className="cc-art-ph-class">{chemicalClass}</div>}
      {!compact && <span className="cc-art-ph-tag">Chờ minh họa</span>}
    </div>
  );
}

/**
 * Thẻ chuẩn 5:8 theo Figma MIND DUEL · V3 IDENTITY SYSTEM
 * (dùng chung cho Thư viện, Bộ bài, Bộ sưu tập, Modal xem chi tiết).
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
  const style = getCardCssVars(card.category, card.chemicalClass, card.graphicTier);
  const isCombatCard = card.category === 'Element' || card.category === 'Compound';
  const classBadge =
    card.category === 'Compound'
      ? (card.chemicalClass || getCardFamilyLabelVi(card.category)).toUpperCase()
      : getCardFamilyLabelVi(card.category);
  const classTooltip = card.chemicalClass || card.categoryLabelVi;
  const deckMeta =
    card.deckSection === 'ExtraDeck'
      ? `EXTRA · STT ${String(card.sourceCardId).padStart(3, '0')}`
      : `MAIN · STT ${String(card.sourceCardId).padStart(3, '0')}`;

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
        <div className="cc-tier-badge" title="Cấp huy hiệu đồ họa I–III (không cộng chỉ số)">
          {getTierRoman(card.graphicTier)}
        </div>
        <div className="cc-title" title={card.name}>
          {card.name}
        </div>
        <div className="cc-formula-box" title={card.formula}>
          {card.formula}
        </div>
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
        <span className="cc-cat-label" title={classTooltip}>
          {classBadge}
        </span>
        {isCombatCard ? (
          <span className="cc-atkdef">
            <span className="cc-atk">ATK {card.baseAtk}</span>
            <span className="cc-stat-sep">·</span>
            <span className="cc-def">DEF {card.baseDef}</span>
          </span>
        ) : (
          <span className="cc-trigger-label">
            <span>KÍCH HOẠT</span>
            <span>THEO HIỆU ỨNG</span>
          </span>
        )}
      </div>

      <div className="cc-ivory-box">
        <div className="cc-ivory-head">HIỆU ỨNG TRONG TRẬN</div>
        <div className="cc-ivory-effect">{card.effectText || 'Lá bài cơ bản không có hiệu ứng đặc biệt.'}</div>
      </div>

      <div className="cc-footer">
        <span className="cc-code">{card.cardCode}</span>
        <span className="cc-meta">{deckMeta}</span>
      </div>
    </div>
  );
}

/**
 * Thẻ Hợp chất chưa mở khóa (tỷ lệ 5:8 đồng bộ mặt sau Extra Deck V3 — Figma 271:32).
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
      <div className="locked-card-art">
        <img src="/assets/cards/cover-extra-deck-v3.jpg" alt="Extra Deck V3" loading="lazy" decoding="async" />
        <div className="locked-card-art-scrim" />
        <div className="locked-padlock">🔒</div>
      </div>
      <div className="locked-card-center">
        <div className="locked-card-label">HỢP CHẤT CHƯA MỞ KHÓA</div>
        <div className="locked-card-hint">
          Tổng hợp thành công trong trận đấu để khám phá công thức, chỉ số &amp; kiến thức!
        </div>
      </div>
      <div className="locked-card-bottom">
        <span>EXTRA DECK · ???</span>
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
  const style = getCardCssVars(card.category, card.chemicalClass);
  const isCombatCard = card.category === 'Element' || card.category === 'Compound';

  const nonCombatLabel =
    card.category === 'Challenge'
      ? 'THỬ THÁCH'
      : card.category === 'Balance'
      ? 'CÂN BẰNG'
      : card.category === 'Spell'
      ? 'BÀI PHÉP'
      : 'BÀI BẪY';

  const subLine =
    card.category === 'Balance'
      ? 'Bù nguyên tử'
      : card.category === 'Challenge'
      ? '20s · +300 LP'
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

      <div className="hmc-header">
        <div className="hmc-name" title={card.name}>
          {card.name}
        </div>
        <span className="hmc-formula-pill">{card.formula}</span>
      </div>

      <div className="hmc-art">
        <CardArtBox
          artworkPath={card.artworkPath}
          name={card.name}
          formula={card.formula}
          chemicalClass={card.chemicalClass}
          compact
        />
      </div>

      <div className="hmc-stats">
        {isCombatCard ? (
          <>
            <span className="hmc-atk">A:{card.effectiveAtk}</span>
            <span className="hmc-sep">·</span>
            <span className="hmc-def">D:{card.effectiveDef}</span>
          </>
        ) : (
          <span className="hmc-kind">{nonCombatLabel}</span>
        )}
      </div>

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
          <img src="/assets/cards/cover-main-deck-v3.jpg" alt="Mặt sau Main Deck V3" className="fc-facedown-cover" decoding="async" />
          <div className="fc-facedown-scrim" />
          <span className="fc-facedown-badge">🛡️ THỦ · ÚP</span>
          <span className="fc-facedown-q">???</span>
          <span className="fc-facedown-sub">Chưa lật bài</span>
        </div>
      </div>
    );
  }

  const style = getCardCssVars(card.category, card.chemicalClass);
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
        <span className="fc-atk">A:{card.effectiveAtk}</span>
        <span className="fc-def">D:{card.effectiveDef}</span>
      </div>
    </div>
  );
}
