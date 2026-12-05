import { useMemo, useRef, useState } from 'react';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type {
  BattlePosition,
  MatchSnapshotDto,
  SynthesisCandidateDto,
  SynthesisCheckResponseDto,
} from '../types/api';
import { CardArtBox } from './ChemCard';

export function SynthesisModal({
  snapshot,
  busy,
  onConfirm,
  onClose,
}: {
  snapshot: MatchSnapshotDto;
  busy: boolean;
  onConfirm: (payload: {
    actionId: string;
    recipeCardCode: string;
    materialInstanceIds: string[];
    balanceCardInstanceId?: string;
    preferredPosition: BattlePosition;
  }) => Promise<void>;
  onClose: () => void;
}) {
  const elementPool = useMemo(() => {
    const fieldEls = snapshot.viewer.monsterSlots
      .filter((s) => s.card && s.card.category === 'Element')
      .map((s) => ({ card: s.card!, sourceLabel: `Ô sân ${s.slotIndex + 1}`, isOnField: true }));
    const handEls = snapshot.viewer.hand
      .filter((c) => c.category === 'Element')
      .map((c) => ({ card: c, sourceLabel: 'Trên tay', isOnField: false }));
    return [...fieldEls, ...handEls];
  }, [snapshot.viewer]);

  const balanceCards = useMemo(
    () => snapshot.viewer.hand.filter((c) => c.category === 'Balance'),
    [snapshot.viewer.hand]
  );

  // Chỉ gợi ý tự động trong chế độ Luyện AI Cơ bản (snapshot.allowSynthesisHints === true)
  const beginnerHints = useMemo(() => {
    if (!snapshot.allowSynthesisHints) return [];
    const owned = new Set(elementPool.map((x) => x.card.formula.toLowerCase()));
    return snapshot.availableSyntheses.filter((r) =>
      r.requiredElements.every((el) => owned.has(el.toLowerCase()))
    );
  }, [snapshot.allowSynthesisHints, snapshot.availableSyntheses, elementPool]);

  const [selectedMaterialIds, setSelectedMaterialIds] = useState<string[]>([]);
  const [selectedBalanceId, setSelectedBalanceId] = useState<string>('');
  const [checkResult, setCheckResult] = useState<SynthesisCheckResponseDto | null>(null);
  const [chosenRecipeCode, setChosenRecipeCode] = useState<string>('');
  const [position, setPosition] = useState<BattlePosition>('Attack');
  const [checking, setChecking] = useState(false);
  const [localError, setLocalError] = useState<string | null>(null);
  const [showHints, setShowHints] = useState<boolean>(true);
  const submittingRef = useRef(false);

  const toggleMaterial = (instanceId: string) => {
    audioService.playSfx('cardSelect');
    setLocalError(null);
    setCheckResult(null);
    setChosenRecipeCode('');
    setSelectedMaterialIds((prev) =>
      prev.includes(instanceId) ? prev.filter((id) => id !== instanceId) : [...prev, instanceId]
    );
  };

  const runMaterialCheck = async (matIds: string[], balId: string) => {
    if (matIds.length < 2) {
      setLocalError('Vui lòng chọn ít nhất 2 lá Nguyên tố trên tay hoặc trên sân để kiểm tra phản ứng.');
      audioService.playSfx('synthesisFail');
      return;
    }
    setChecking(true);
    setLocalError(null);
    try {
      const res = await api.checkSynthesisMaterials(snapshot.matchId, matIds, balId || null);
      setCheckResult(res);
      if (res.validMatches.length > 0) {
        setChosenRecipeCode(res.validMatches[0].recipeCardCode);
        audioService.playSfx('click');
      } else {
        setChosenRecipeCode('');
        audioService.playSfx('synthesisFail');
      }
    } catch (ex) {
      setLocalError(ex instanceof ApiError ? ex.message : 'Không thể kiểm tra tổ hợp nguyên liệu.');
      audioService.playSfx('synthesisFail');
    } finally {
      setChecking(false);
    }
  };

  // Khi người mới bấm 1 gợi ý ở chế độ AI Cơ bản -> tự điền nguyên liệu tương ứng & kiểm tra
  const applyBeginnerHint = async (hint: SynthesisCandidateDto) => {
    const picked: string[] = [];
    const used = new Set<string>();
    const fieldFull = snapshot.viewer.monsterSlots.every((s) => Boolean(s.card));
    let usedField = false;

    for (const el of hint.requiredElements) {
      let match =
        fieldFull && !usedField
          ? elementPool.find((x) => x.isOnField && x.card.formula.toLowerCase() === el.toLowerCase() && !used.has(x.card.instanceId))
          : undefined;
      if (match) usedField = true;
      match = match || elementPool.find((x) => x.card.formula.toLowerCase() === el.toLowerCase() && !used.has(x.card.instanceId));
      if (match) {
        picked.push(match.card.instanceId);
        used.add(match.card.instanceId);
      }
    }
    const nextBal = hint.requiresBalanceCard && balanceCards[0] ? balanceCards[0].instanceId : '';
    setSelectedMaterialIds(picked);
    setSelectedBalanceId(nextBal);
    await runMaterialCheck(picked, nextBal);
    setChosenRecipeCode(hint.recipeCardCode);
  };

  const chosenCandidate = checkResult?.validMatches.find((m) => m.recipeCardCode === chosenRecipeCode) || null;

  const handleConfirmSubmit = async () => {
    if (!chosenCandidate || submittingRef.current || busy) return;
    submittingRef.current = true;
    setLocalError(null);
    const actionId = crypto.randomUUID();
    try {
      await onConfirm({
        actionId,
        recipeCardCode: chosenCandidate.recipeCardCode,
        materialInstanceIds: selectedMaterialIds,
        balanceCardInstanceId: selectedBalanceId || undefined,
        preferredPosition: position,
      });
    } catch (err) {
      setLocalError(err instanceof Error ? err.message : 'Không thể tổng hợp hợp chất.');
      audioService.playSfx('synthesisFail');
    } finally {
      submittingRef.current = false;
    }
  };

  const selectedSymbolsPreview = selectedMaterialIds
    .map((id) => elementPool.find((x) => x.card.instanceId === id)?.card.formula)
    .filter(Boolean)
    .join(' + ');

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="modal-box"
        style={{ maxWidth: 960, borderColor: 'var(--cat-compound)' }}
        onClick={(e) => e.stopPropagation()}
      >
        <div className="modal-header">
          <div>
            <h3 className="section-title" style={{ color: 'var(--cat-compound)' }}>
              ⚗️ TỔNG HỢP HỢP CHẤT (CHỌN NGUYÊN LIỆU TRƯỚC)
            </h3>
            <p className="muted-text">
              Bước 1: Chọn các lá Nguyên tố (và CB-∞ nếu cần) → Bước 2: Kiểm tra phản ứng → Bước 3: Chọn hợp chất &amp;
              Triệu hồi. Thất bại hoặc hủy sẽ <strong>không mất lá bài nào</strong>.
            </p>
          </div>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Hủy (Esc)
          </button>
        </div>

        {localError && <div className="error-banner">{localError}</div>}

        {/* Gợi ý tự động CHỈ hiển thị ở chế độ AI Cơ bản */}
        {snapshot.allowSynthesisHints ? (
          <div className="lab-panel" style={{ padding: 12, marginBottom: 14, borderColor: 'rgba(104, 245, 171, 0.55)' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, flexWrap: 'wrap', marginBottom: showHints ? 8 : 0 }}>
              <div className="form-label" style={{ color: 'var(--cat-spell)', flex: 1, minWidth: 200 }}>
                💡 Gợi ý cho người mới (Chế độ AI Cơ bản · {beginnerHints.length} công thức khả dụng)
              </div>
              <button type="button" className="btn btn-ghost btn-sm" style={{ flexShrink: 0 }} onClick={() => setShowHints((v) => !v)}>
                {showHints ? 'Ẩn gợi ý' : 'Hiện gợi ý'}
              </button>
            </div>
            {showHints && (
              <div style={{ display: 'flex', gap: 8, overflowX: 'auto', paddingBottom: 4 }}>
                {beginnerHints.length === 0 ? (
                  <span className="muted-text">Chưa đủ nguyên tố trên tay/sân để tạo hợp chất.</span>
                ) : (
                  beginnerHints.slice(0, 12).map((h) => (
                    <button
                      key={h.recipeCardCode}
                      type="button"
                      className="btn btn-ghost btn-sm"
                      style={{
                        flexShrink: 0,
                        borderColor: h.canSynthesizeNow ? 'var(--cat-spell)' : '#ffd966',
                        flexDirection: 'column',
                        alignItems: 'flex-start',
                        gap: 2,
                        padding: '6px 10px',
                      }}
                      onClick={() => void applyBeginnerHint(h)}
                    >
                      <span style={{ fontWeight: 800, color: '#fff' }}>
                        {h.formula} · {h.name}
                      </span>
                      <span style={{ fontSize: 10.5, color: h.canSynthesizeNow ? '#86f7bc' : '#ffe28a' }}>
                        [{h.requiredElements.join(' + ')}]{h.requiresBalanceCard ? ' + CB-∞' : ''}
                        {h.requiresHeating ? ' + t°' : ''}
                      </span>
                    </button>
                  ))
                )}
              </div>
            )}
          </div>
        ) : (
          <div className="info-banner" style={{ marginBottom: 14 }}>
            🧠 <strong>Chế độ {snapshot.mode === 'PracticeAiHard' ? 'Thử thách AI' : 'Đấu Online 1v1'}:</strong> Tắt
            gợi ý tự động — hãy tự vận dụng kiến thức Hóa học THCS để chọn đúng nguyên liệu và bấm{' '}
            <strong>Kiểm tra nguyên liệu</strong>!
          </div>
        )}

        <div className="two-col-grid">
          {/* BƯỚC 1: CHỌN NGUYÊN LIỆU + CB-∞ */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="lab-panel" style={{ padding: 14 }}>
              <div className="form-label" style={{ color: 'var(--cat-element)', marginBottom: 8 }}>
                Bước 1 · Chọn Nguyên tố làm nguyên liệu ({selectedMaterialIds.length} đã chọn)
              </div>

              {elementPool.length === 0 ? (
                <p className="muted-text">Bạn chưa có lá Nguyên tố nào trên tay hoặc trên sân.</p>
              ) : (
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: 8, maxHeight: 270, overflowY: 'auto' }}>
                  {elementPool.map(({ card, sourceLabel }) => {
                    const isPicked = selectedMaterialIds.includes(card.instanceId);
                    return (
                      <button
                        key={card.instanceId}
                        type="button"
                        className="mode-card"
                        style={{
                          padding: '8px 10px',
                          borderColor: isPicked ? 'var(--cat-spell)' : 'rgba(92, 212, 255, 0.35)',
                          background: isPicked ? 'rgba(21, 138, 87, 0.28)' : undefined,
                          boxShadow: isPicked ? '0 0 0 1.5px var(--cat-spell)' : undefined,
                        }}
                        onClick={() => toggleMaterial(card.instanceId)}
                      >
                        <div style={{ display: 'flex', alignItems: 'center', gap: 8, minWidth: 0 }}>
                          <div
                            style={{
                              width: 34,
                              aspectRatio: '5 / 8',
                              borderRadius: 4,
                              overflow: 'hidden',
                              border: '1px solid var(--cat-element)',
                              flexShrink: 0,
                              background: '#0a1b3b',
                            }}
                          >
                            <CardArtBox
                              artworkPath={card.artworkPath}
                              name={card.name}
                              formula={card.formula}
                              compact
                            />
                          </div>
                          <div style={{ minWidth: 0 }}>
                            <div style={{ fontWeight: 800, fontSize: 12.5, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                              {card.formula} · {card.name}
                            </div>
                            <div style={{ fontSize: 10.5, color: 'var(--card-meta-muted)' }}>
                              {sourceLabel} · A:{card.effectiveAtk}/D:{card.effectiveDef}
                            </div>
                          </div>
                        </div>
                        <span style={{ fontSize: 13, fontWeight: 900, color: isPicked ? 'var(--cat-spell)' : '#7ea6cc' }}>
                          {isPicked ? '✓' : '+'}
                        </span>
                      </button>
                    );
                  })}
                </div>
              )}

              {/* Tùy chọn đính kèm CB-∞ */}
              <div style={{ marginTop: 12, paddingTop: 10, borderTop: '1px solid rgba(92, 212, 255, 0.22)' }}>
                <div className="form-label" style={{ color: 'var(--cat-balance)', marginBottom: 6 }}>
                  Tùy chọn · Kèm 1 lá Cân Bằng nguyên tử (CB-∞) cho hợp chất phức tạp
                </div>
                {balanceCards.length > 0 ? (
                  <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13, cursor: 'pointer' }}>
                    <input
                      type="checkbox"
                      checked={Boolean(selectedBalanceId)}
                      onChange={(e) => {
                        const nextBal = e.target.checked ? balanceCards[0].instanceId : '';
                        setSelectedBalanceId(nextBal);
                        setCheckResult(null);
                        setChosenRecipeCode('');
                      }}
                    />
                    <span>
                      Đính kèm <strong>CB-∞</strong> (Đang có {balanceCards.length} lá trên tay)
                    </span>
                  </label>
                ) : (
                  <span className="muted-text" style={{ fontSize: 12 }}>
                    Bạn chưa có lá CB-∞ trên tay (vẫn tổng hợp được các hợp chất đơn giản hoặc FeO / Fe₂O₃).
                  </span>
                )}
              </div>
            </div>

            <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10, flexWrap: 'wrap' }}>
              <div style={{ fontSize: 12.5, color: '#cde8ff' }}>
                Tổ hợp đang chọn:{' '}
                <strong style={{ color: 'var(--cat-compound)' }}>
                  {selectedSymbolsPreview || '(Chưa chọn)'}
                  {selectedBalanceId ? ' + CB-∞' : ''}
                </strong>
              </div>
              <button
                type="button"
                className="btn btn-primary"
                disabled={checking || selectedMaterialIds.length < 2}
                onClick={() => void runMaterialCheck(selectedMaterialIds, selectedBalanceId)}
              >
                {checking ? 'Đang kiểm tra...' : '⚗️ Kiểm tra nguyên liệu'}
              </button>
            </div>
          </div>

          {/* BƯỚC 2 & 3: KẾT QUẢ PHẢN ỨNG & TRIỆU HỒI */}
          <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
            <div className="lab-panel" style={{ padding: 14, minHeight: 240 }}>
              <div className="form-label" style={{ color: 'var(--cat-compound)', marginBottom: 8 }}>
                Bước 2 · Hợp chất hợp lệ từ nguyên liệu đã chọn
              </div>

              {!checkResult ? (
                <p className="muted-text" style={{ lineHeight: 1.6 }}>
                  Chọn ít nhất 2 lá Nguyên tố ở cột trái rồi bấm <strong>Kiểm tra nguyên liệu</strong>.
                  <br />• Nếu tạo được nhiều chất (ví dụ <code>Fe + O</code> tạo được cả <code>FeO</code> và{' '}
                  <code>Fe₂O₃</code>), bạn sẽ được chọn chất muốn triệu hồi.
                  <br />• Nếu thiếu điều kiện (<code>CB-∞</code>, <code>Đun nóng</code>, hoặc đầy 5 ô sân), hệ thống sẽ
                  báo rõ lý do mà <strong>không làm mất bài</strong>.
                </p>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
                  {checkResult.errorMessage && <div className="error-banner" style={{ marginBottom: 0 }}>{checkResult.errorMessage}</div>}

                  {checkResult.validMatches.length > 0 && (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 8, maxHeight: 230, overflowY: 'auto' }}>
                      {checkResult.validMatches.map((m) => {
                        const active = chosenRecipeCode === m.recipeCardCode;
                        return (
                          <button
                            key={m.recipeCardCode}
                            type="button"
                            className="mode-card"
                            style={{
                              padding: '9px 12px',
                              borderColor: active ? 'var(--cat-spell)' : 'rgba(196, 154, 255, 0.5)',
                              background: active ? 'rgba(21, 138, 87, 0.28)' : undefined,
                            }}
                            onClick={() => {
                              audioService.playSfx('cardSelect');
                              setChosenRecipeCode(m.recipeCardCode);
                            }}
                          >
                            <div style={{ display: 'flex', alignItems: 'center', gap: 10, minWidth: 0 }}>
                              <div
                                style={{
                                  width: 38,
                                  aspectRatio: '5 / 8',
                                  borderRadius: 4,
                                  overflow: 'hidden',
                                  border: '1px solid var(--cat-compound)',
                                  flexShrink: 0,
                                  background: '#0a1b3b',
                                }}
                              >
                                <CardArtBox
                                  artworkPath={m.artworkPath}
                                  name={m.name}
                                  formula={m.formula}
                                  compact
                                />
                              </div>
                              <div style={{ minWidth: 0 }}>
                                <div style={{ fontWeight: 800, fontSize: 13.5 }}>
                                  {m.name} <span style={{ color: 'var(--cat-compound)' }}>({m.formula})</span>
                                </div>
                                <div style={{ fontSize: 11, color: 'var(--hud-label-ice)' }}>
                                  {m.chemicalClass} · ATK {m.baseAtk} / DEF {m.baseDef}
                                </div>
                                {m.effectText && (
                                  <div style={{ fontSize: 10.5, color: 'var(--card-meta-muted)', marginTop: 2 }}>
                                    {m.effectText}
                                  </div>
                                )}
                              </div>
                            </div>
                            <span style={{ fontWeight: 900, color: active ? 'var(--cat-spell)' : '#c49aff', fontSize: 12 }}>
                              {active ? '✓ CHỌN' : 'Chọn'}
                            </span>
                          </button>
                        );
                      })}
                    </div>
                  )}

                  {checkResult.blockedMatches.length > 0 && (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
                      <div className="form-label" style={{ color: '#ffd966' }}>
                        Công thức phù hợp nguyên tố nhưng chưa đủ điều kiện:
                      </div>
                      {checkResult.blockedMatches.map((b) => (
                        <div
                          key={b.recipeCardCode}
                          style={{
                            padding: '8px 10px',
                            borderRadius: 8,
                            background: 'rgba(255, 217, 102, 0.1)',
                            border: '1px solid rgba(255, 217, 102, 0.45)',
                            fontSize: 12,
                          }}
                        >
                          <strong>
                            {b.name} ({b.formula})
                          </strong>{' '}
                          — <span style={{ color: '#ffe58f' }}>{b.unavailableReason}</span>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              )}
            </div>

            {chosenCandidate && (
              <div className="lab-panel" style={{ padding: 14, borderColor: 'var(--cat-spell)' }}>
                <div className="form-label" style={{ marginBottom: 8 }}>
                  Bước 3 · Chọn thế triệu hồi {chosenCandidate.formula}
                </div>
                <div style={{ display: 'flex', gap: 10, marginBottom: 12 }}>
                  <button
                    type="button"
                    className={`btn btn-sm ${position === 'Attack' ? 'btn-danger' : 'btn-ghost'}`}
                    onClick={() => setPosition('Attack')}
                  >
                    ⚔ Thế Công (ATK {chosenCandidate.baseAtk})
                  </button>
                  <button
                    type="button"
                    className={`btn btn-sm ${position === 'Defense' ? 'btn-primary' : 'btn-ghost'}`}
                    onClick={() => setPosition('Defense')}
                  >
                    🛡 Thế Thủ (DEF {chosenCandidate.baseDef})
                  </button>
                </div>

                <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10 }}>
                  <button type="button" className="btn btn-ghost" onClick={onClose}>
                    Hủy (Không mất bài)
                  </button>
                  <button
                    type="button"
                    className="btn btn-purple"
                    disabled={busy || submittingRef.current}
                    onClick={() => void handleConfirmSubmit()}
                  >
                    {busy ? 'Đang tổng hợp...' : `⚗️ Xác nhận Tổng hợp ${chosenCandidate.formula}`}
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
