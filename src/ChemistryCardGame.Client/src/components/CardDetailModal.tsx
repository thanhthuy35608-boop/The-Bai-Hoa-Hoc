import { useEffect } from 'react';
import type { CardDefinitionDto } from '../types/api';
import { ChemCardFull } from './ChemCard';

export function CardDetailModal({
  card,
  onClose,
}: {
  card: CardDefinitionDto | null;
  onClose: () => void;
}) {
  useEffect(() => {
    if (!card) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        onClose();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [card, onClose]);

  if (!card) return null;

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 880 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <div>
            <h3 className="section-title">
              {card.name} ({card.formula})
            </h3>
            <p className="muted-text">
              Mã thẻ: <strong>{card.cardCode}</strong> · STT {String(card.sourceCardId).padStart(3, '0')} · Phân loại:{' '}
              <strong style={{ color: 'var(--cat-element)' }}>{card.chemicalClass || card.categoryLabelVi}</strong> · Chủ đề:{' '}
              {card.topic}
            </p>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng (Esc)
          </button>
        </div>

        <div style={{ display: 'flex', gap: 22, flexWrap: 'wrap', alignItems: 'flex-start' }}>
          <ChemCardFull card={card} modalSize />

          <div style={{ flex: 1, minWidth: 260, display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="lab-panel" style={{ padding: 14 }}>
              <div className="form-label" style={{ color: 'var(--cat-element)', marginBottom: 6 }}>
                1. Hiệu ứng trong trận đấu
              </div>
              <p style={{ margin: 0, fontSize: 13.5, lineHeight: 1.55 }}>
                {card.effectText || 'Lá bài cơ bản không có hiệu ứng đặc biệt.'}
              </p>
              {card.deckSection === 'MainDeck' && (
                <div className="muted-text" style={{ marginTop: 8, fontSize: 12 }}>
                  Giới hạn tối đa trong bộ bài 40 lá: <strong>{card.maxCopies} bản</strong>.
                </div>
              )}
            </div>

            <div className="lab-panel" style={{ padding: 14, borderColor: 'rgba(104, 245, 171, 0.48)' }}>
              <div className="form-label" style={{ color: 'var(--cat-spell)', marginBottom: 6 }}>
                2. Kiến thức Hóa học THCS
              </div>
              <p style={{ margin: 0, fontSize: 13.5, lineHeight: 1.6 }}>
                {card.knowledgeText || 'Đang cập nhật kiến thức chi tiết từ chương trình Hóa học THCS.'}
              </p>
            </div>

            {card.synthesis && (
              <div className="lab-panel" style={{ padding: 14, borderColor: 'rgba(196, 154, 255, 0.5)' }}>
                <div className="form-label" style={{ color: 'var(--cat-compound)', marginBottom: 6 }}>
                  3. Quy tắc Tổng hợp Hợp chất
                </div>
                <p style={{ margin: 0, fontSize: 13, lineHeight: 1.6 }}>
                  • Phân loại chất: <strong>{card.chemicalClass || card.categoryLabelVi}</strong>
                  <br />• Độ phức tạp:{' '}
                  <strong>{card.synthesis.isComplex ? 'Hợp chất phức tạp' : 'Hợp chất đơn giản'}</strong>
                  <br />• Nguyên tố bắt buộc (1 lá/loại):{' '}
                  <strong>{card.synthesis.requiredElements.join(' + ')}</strong>
                  <br />• Lá Cân Bằng nguyên tử (CB-∞):{' '}
                  <strong>
                    {card.synthesis.requiresBalanceCard
                      ? 'Bắt buộc +1 lá CB-∞'
                      : card.synthesis.allowDirectWithoutBalance
                      ? 'Tổng hợp trực tiếp không cần CB-∞ (theo quy ước chuẩn)'
                      : 'Không cần sử dụng'}
                  </strong>
                  {card.synthesis.requiresHeating && (
                    <>
                      <br />• Điều kiện bổ sung: <strong>Phải kích hoạt Bài phép Đun nóng (t°) trong lượt</strong>
                    </>
                  )}
                </p>
              </div>
            )}

            <div className="safety-banner">
              ⚠{' '}
              {card.safetyNote ||
                'Mô phỏng học tập THCS — ATK/DEF là chỉ số trò chơi; tuyệt đối không tự thực hiện thí nghiệm hóa học.'}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
