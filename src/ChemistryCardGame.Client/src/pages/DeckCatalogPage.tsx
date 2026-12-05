import { useEffect, useMemo, useState } from 'react';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type {
  CardDefinitionDto,
  CompoundCollectionDto,
  CustomDeckDto,
  DeckValidationResultDto,
  KnowledgeTopicDto,
} from '../types/api';
import { ChemCardFull, LockedCompoundCard } from '../components/ChemCard';
import { CardDetailModal } from '../components/CardDetailModal';

type MainTab = 'decks' | 'collection' | 'mainCards' | 'knowledge';

export function DeckCatalogPage() {
  const [tab, setTab] = useState<MainTab>('decks');
  const [cards, setCards] = useState<CardDefinitionDto[]>([]);
  const [decks, setDecks] = useState<CustomDeckDto[]>([]);
  const [collection, setCollection] = useState<CompoundCollectionDto | null>(null);
  const [knowledge, setKnowledge] = useState<KnowledgeTopicDto[]>([]);

  const [search, setSearch] = useState('');
  const [classFilter, setClassFilter] = useState<string>('ALL');
  const [unlockFilter, setUnlockFilter] = useState<'ALL' | 'UNLOCKED' | 'LOCKED'>('ALL');
  const [builderFilter, setBuilderFilter] = useState<'ALL' | 'Element' | 'Spell' | 'Trap'>('ALL');
  const [builderSearch, setBuilderSearch] = useState('');

  // Custom Deck Builder state
  const [editingDeckId, setEditingDeckId] = useState<string | null>(null); // 'NEW' or existing custom deckId
  const [draftName, setDraftName] = useState('');
  const [draftCounts, setDraftCounts] = useState<Record<string, number>>({});
  const [serverValidation, setServerValidation] = useState<DeckValidationResultDto | null>(null);
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const [selectedCard, setSelectedCard] = useState<CardDefinitionDto | null>(null);

  const reloadAll = async () => {
    const [c, d, col, k] = await Promise.all([
      api.getCards(),
      api.getMyDecks(),
      api.getCompoundCollection(),
      api.getKnowledge(),
    ]);
    setCards(c);
    setDecks(d);
    setCollection(col);
    setKnowledge(k);
  };

  useEffect(() => {
    void reloadAll();
  }, []);

  const cardByCode = useMemo(() => {
    const map = new Map<string, CardDefinitionDto>();
    for (const c of cards) map.set(c.cardCode, c);
    return map;
  }, [cards]);

  // Chỉ các thẻ hợp lệ cho bộ bài 40 lá (Element, Spell, Balance, Trap — 0 Compound, 0 Challenge)
  const buildableCards = useMemo(
    () =>
      cards.filter(
        (c) =>
          c.deckSection === 'MainDeck' &&
          (c.category === 'Element' || c.category === 'Spell' || c.category === 'Balance' || c.category === 'Trap')
      ),
    [cards]
  );

  // Live calculation for Deck Builder
  const draftSummary = useMemo(() => {
    let elements = 0;
    let spells = 0;
    let traps = 0;
    const errors: string[] = [];
    for (const [code, qty] of Object.entries(draftCounts)) {
      if (qty <= 0) continue;
      const def = cardByCode.get(code);
      if (!def) continue;
      if (def.category === 'Element') elements += qty;
      else if (def.category === 'Spell' || def.category === 'Balance') spells += qty;
      else if (def.category === 'Trap') traps += qty;
      if (qty > def.maxCopies) {
        errors.push(`"${def.name}" vượt giới hạn tối đa ${def.maxCopies} bản (đang chọn ${qty}).`);
      }
    }
    const total = elements + spells + traps;
    if (total !== 40) errors.push(`Bộ bài cần đúng 40 lá (hiện có ${total}/40).`);
    if (elements !== 32) errors.push(`Cần đúng 32 lá Nguyên tố (hiện có ${elements}/32).`);
    if (spells !== 5) errors.push(`Cần đúng 5 lá Bài Phép / CB-∞ (hiện có ${spells}/5).`);
    if (traps !== 3) errors.push(`Cần đúng 3 lá Bài Bẫy (hiện có ${traps}/3).`);
    return { total, elements, spells, traps, errors, isValid: errors.length === 0 };
  }, [draftCounts, cardByCode]);

  const startNewBuilder = (seedDeck?: CustomDeckDto) => {
    setErrorMsg(null);
    setStatusMsg(null);
    setServerValidation(null);
    setEditingDeckId('NEW');
    setDraftName(seedDeck ? `${seedDeck.name} (Bản sao)` : 'Bộ bài Chiến thuật mới');
    const next: Record<string, number> = {};
    if (seedDeck) {
      for (const e of seedDeck.entries) next[e.cardCode] = e.quantity;
    }
    setDraftCounts(next);
  };

  const startEditCustomDeck = (deck: CustomDeckDto) => {
    setErrorMsg(null);
    setStatusMsg(null);
    setServerValidation(null);
    setEditingDeckId(deck.deckId);
    setDraftName(deck.name);
    const next: Record<string, number> = {};
    for (const e of deck.entries) next[e.cardCode] = e.quantity;
    setDraftCounts(next);
  };

  const adjustCardCount = (card: CardDefinitionDto, delta: number) => {
    setServerValidation(null);
    setDraftCounts((prev) => {
      const cur = prev[card.cardCode] || 0;
      const nextVal = Math.max(0, Math.min(card.maxCopies, cur + delta));
      const copy = { ...prev };
      if (nextVal === 0) delete copy[card.cardCode];
      else copy[card.cardCode] = nextVal;
      return copy;
    });
  };

  const handleValidateOnServer = async () => {
    setErrorMsg(null);
    setBusy(true);
    try {
      const entries = Object.entries(draftCounts)
        .filter(([, q]) => q > 0)
        .map(([cardCode, quantity]) => ({ cardCode, quantity }));
      const res = await api.validateDeck({ name: draftName.trim() || 'Bộ bài', entries });
      setServerValidation(res);
      if (res.isValid) {
        setStatusMsg('Bộ bài đạt chuẩn 40 lá (32 Nguyên tố + 5 Phép + 3 Bẫy) — sẵn sàng lưu!');
      }
    } catch (ex) {
      setErrorMsg(ex instanceof ApiError ? ex.message : 'Không thể kiểm tra bộ bài.');
    } finally {
      setBusy(false);
    }
  };

  const handleSaveDeck = async () => {
    setErrorMsg(null);
    setStatusMsg(null);
    if (!draftName.trim()) {
      setErrorMsg('Vui lòng đặt tên cho bộ bài.');
      return;
    }
    setBusy(true);
    try {
      const entries = Object.entries(draftCounts)
        .filter(([, q]) => q > 0)
        .map(([cardCode, quantity]) => ({ cardCode, quantity }));
      const saved =
        editingDeckId && editingDeckId !== 'NEW'
          ? await api.updateDeck(editingDeckId, { name: draftName.trim(), entries })
          : await api.createDeck({ name: draftName.trim(), entries });
      await reloadAll();
      setEditingDeckId(null);
      setStatusMsg(`Đã lưu bộ bài "${saved.name}" thành công!`);
      audioService.playSfx('click');
    } catch (ex) {
      setErrorMsg(ex instanceof ApiError ? ex.message : 'Bộ bài chưa hợp lệ, vui lòng kiểm tra lại tỷ lệ 32/5/3.');
    } finally {
      setBusy(false);
    }
  };

  const handleSelectActiveDeck = async (deckId: string) => {
    setErrorMsg(null);
    setBusy(true);
    try {
      await api.selectDeck(deckId);
      await reloadAll();
      setStatusMsg('Đã đặt làm bộ bài thi đấu mặc định!');
      audioService.playSfx('click');
    } catch (ex) {
      setErrorMsg(ex instanceof ApiError ? ex.message : 'Không thể chọn bộ bài này.');
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteDeck = async (deckId: string, name: string) => {
    setErrorMsg(null);
    setBusy(true);
    try {
      await api.deleteDeck(deckId);
      await reloadAll();
      setStatusMsg(`Đã xóa bộ bài "${name}".`);
    } catch (ex) {
      setErrorMsg(ex instanceof ApiError ? ex.message : 'Không thể xóa bộ bài.');
    } finally {
      setBusy(false);
    }
  };

  // Filtered builder cards
  const filteredBuilderPool = useMemo(() => {
    const q = builderSearch.trim().toLowerCase();
    return buildableCards.filter((c) => {
      if (builderFilter === 'Element' && c.category !== 'Element') return false;
      if (builderFilter === 'Spell' && c.category !== 'Spell' && c.category !== 'Balance') return false;
      if (builderFilter === 'Trap' && c.category !== 'Trap') return false;
      if (!q) return true;
      return (
        c.name.toLowerCase().includes(q) ||
        c.formula.toLowerCase().includes(q) ||
        c.chemicalClass.toLowerCase().includes(q)
      );
    });
  }, [buildableCards, builderFilter, builderSearch]);

  // Filtered Collection items
  const availableCompoundClasses = useMemo(() => {
    const set = new Set<string>();
    for (const item of collection?.items || []) {
      if (item.isUnlocked && item.card?.chemicalClass) set.add(item.card.chemicalClass);
    }
    return Array.from(set).sort();
  }, [collection]);

  const filteredCollection = useMemo(() => {
    const q = search.trim().toLowerCase();
    return (collection?.items || []).filter((item) => {
      if (unlockFilter === 'UNLOCKED' && !item.isUnlocked) return false;
      if (unlockFilter === 'LOCKED' && item.isUnlocked) return false;
      if (classFilter !== 'ALL') {
        if (!item.isUnlocked || item.card?.chemicalClass !== classFilter) return false;
      }
      if (!q) return true;
      if (item.cardCode.toLowerCase().includes(q) || String(item.sourceCardId).includes(q)) return true;
      if (item.isUnlocked && item.card) {
        return (
          item.card.name.toLowerCase().includes(q) ||
          item.card.formula.toLowerCase().includes(q) ||
          item.card.chemicalClass.toLowerCase().includes(q)
        );
      }
      return false;
    });
  }, [collection, unlockFilter, classFilter, search]);

  // Filtered Main Deck cards catalog
  const mainDeckCards = useMemo(() => {
    const q = search.trim().toLowerCase();
    return cards.filter((c) => {
      if (c.deckSection !== 'MainDeck') return false;
      if (classFilter !== 'ALL' && c.chemicalClass !== classFilter && c.categoryLabelVi !== classFilter) return false;
      if (!q) return true;
      return (
        c.name.toLowerCase().includes(q) ||
        c.formula.toLowerCase().includes(q) ||
        c.chemicalClass.toLowerCase().includes(q) ||
        c.cardCode.toLowerCase().includes(q)
      );
    });
  }, [cards, search, classFilter]);

  const unlockedCount = collection?.unlockedCount ?? 0;
  const totalCompounds = collection?.totalCompounds ?? 188;
  const unlockPct = Math.round((unlockedCount / Math.max(1, totalCompounds)) * 100);

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="lab-panel-header">
          <div>
            <h2 className="section-title">🃏 BỘ BÀI 40 LÁ &amp; BỘ SƯU TẬP KHÁM PHÁ (224 THẺ)</h2>
            <p className="muted-text">
              Bộ bài thi đấu chuẩn gồm đúng <strong>40 lá (32 Nguyên tố + 5 Bài Phép/CB-∞ + 3 Bài Bẫy)</strong>. Hợp
              chất không đưa vào bộ bài 40 lá mà được <strong>tổng hợp &amp; mở khóa vĩnh viễn</strong> vào Bộ sưu tập!
            </p>
          </div>
          {tab === 'decks' && !editingDeckId && (
            <button className="btn btn-primary" onClick={() => startNewBuilder(decks.find((d) => d.isPreset))}>
              + Tạo Bộ bài tùy chỉnh (40 lá)
            </button>
          )}
        </div>

        <div className="tabs-row" style={{ marginBottom: 0 }}>
          <button
            className={`tab-btn ${tab === 'decks' ? 'active' : ''}`}
            onClick={() => {
              setTab('decks');
              setClassFilter('ALL');
            }}
          >
            🎴 Bộ bài thi đấu ({decks.length})
          </button>
          <button
            className={`tab-btn ${tab === 'collection' ? 'active' : ''}`}
            onClick={() => {
              setTab('collection');
              setClassFilter('ALL');
              setEditingDeckId(null);
            }}
          >
            🧪 Bộ sưu tập Hợp chất ({unlockedCount}/{totalCompounds})
          </button>
          <button
            className={`tab-btn ${tab === 'mainCards' ? 'active' : ''}`}
            onClick={() => {
              setTab('mainCards');
              setClassFilter('ALL');
              setEditingDeckId(null);
            }}
          >
            ⚛️ Kho thẻ Main Deck ({cards.filter((c) => c.deckSection === 'MainDeck').length})
          </button>
          <button
            className={`tab-btn ${tab === 'knowledge' ? 'active' : ''}`}
            onClick={() => {
              setTab('knowledge');
              setEditingDeckId(null);
            }}
          >
            📘 Kiến thức THCS ({knowledge.length})
          </button>
        </div>
      </div>

      {statusMsg && <div className="success-banner">{statusMsg}</div>}
      {errorMsg && <div className="error-banner">{errorMsg}</div>}

      {/* ============================================================ */}
      {/* TAB 1: BỘ BÀI THI ĐẤU & TRÌNH TẠO BỘ BÀI 40 LÁ               */}
      {/* ============================================================ */}
      {tab === 'decks' && !editingDeckId && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="three-col-grid">
            {decks.map((d) => (
              <div
                key={d.deckId}
                className="lab-panel"
                style={{
                  borderColor: d.isSelected ? 'var(--cat-spell)' : d.isPreset ? 'var(--cat-element)' : 'var(--cat-compound)',
                  display: 'flex',
                  flexDirection: 'column',
                  justifyContent: 'space-between',
                  gap: 12,
                }}
              >
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, marginBottom: 6 }}>
                    <span className="brand-badge" style={{ borderColor: d.isPreset ? 'var(--cat-element)' : 'var(--cat-compound)' }}>
                      {d.isPreset ? '⭐ BỘ CHUẨN' : '🛠️ TỰ CHỌN'}
                    </span>
                    {d.isSelected && (
                      <span style={{ fontSize: 11.5, fontWeight: 900, color: 'var(--cat-spell)' }}>✓ ĐANG CHỌN</span>
                    )}
                  </div>
                  <h3 style={{ margin: '0 0 6px', fontSize: 16, fontWeight: 800 }}>{d.name}</h3>
                  {d.description && <p className="muted-text" style={{ marginBottom: 8 }}>{d.description}</p>}
                  <div style={{ fontSize: 12, fontFamily: 'var(--font-mono)', color: 'var(--hud-label-ice)' }}>
                    Tổng: <strong>{d.validation.totalCards}/40</strong> · Nguyên tố:{' '}
                    <strong>{d.validation.elementCount}</strong> · Phép: <strong>{d.validation.spellCount}</strong> ·
                    Bẫy: <strong>{d.validation.trapCount}</strong>
                  </div>
                </div>

                <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                  {!d.isSelected && d.validation.isValid && (
                    <button className="btn btn-success btn-sm" disabled={busy} onClick={() => void handleSelectActiveDeck(d.deckId)}>
                      ✓ Chọn thi đấu
                    </button>
                  )}
                  <button className="btn btn-ghost btn-sm" onClick={() => startNewBuilder(d)}>
                    📋 Nhân bản sửa
                  </button>
                  {!d.isPreset && (
                    <>
                      <button className="btn btn-primary btn-sm" onClick={() => startEditCustomDeck(d)}>
                        ✏️ Sửa
                      </button>
                      <button className="btn btn-danger btn-sm" disabled={busy} onClick={() => void handleDeleteDeck(d.deckId, d.name)}>
                        🗑️
                      </button>
                    </>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* TRÌNH TẠO / CHỈNH SỬA BỘ BÀI TÙY CHỈNH 40 LÁ */}
      {tab === 'decks' && editingDeckId && (
        <div className="deck-builder-grid">
          {/* CỘT TRÁI: KHO THẺ ĐƯỢC PHÉP CHỌN */}
          <div className="lab-panel">
            <div className="lab-panel-header">
              <h3 className="section-title" style={{ fontSize: 17 }}>
                Chọn thẻ vào bộ bài (Giới hạn bản sao theo Excel)
              </h3>
              <input
                className="form-input"
                style={{ width: 220 }}
                placeholder="Tìm Nguyên tố, Phép, Bẫy..."
                value={builderSearch}
                onChange={(e) => setBuilderSearch(e.target.value)}
              />
            </div>

            <div className="tabs-row" style={{ marginBottom: 12 }}>
              {[
                { key: 'ALL', label: `Tất cả (${buildableCards.length})` },
                { key: 'Element', label: 'Nguyên tố (Cần 32)' },
                { key: 'Spell', label: 'Phép & CB-∞ (Cần 5)' },
                { key: 'Trap', label: 'Bài Bẫy (Cần 3)' },
              ].map((f) => (
                <button
                  key={f.key}
                  className={`tab-btn ${builderFilter === f.key ? 'active' : ''}`}
                  onClick={() => setBuilderFilter(f.key as typeof builderFilter)}
                >
                  {f.label}
                </button>
              ))}
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(215px, 1fr))', gap: 10, maxHeight: 560, overflowY: 'auto' }}>
              {filteredBuilderPool.map((card) => {
                const count = draftCounts[card.cardCode] || 0;
                return (
                  <div
                    key={card.cardCode}
                    className="lab-panel"
                    style={{
                      padding: 10,
                      borderColor: count > 0 ? 'var(--cat-spell)' : 'rgba(92,212,255,0.28)',
                      display: 'flex',
                      flexDirection: 'column',
                      justifyContent: 'space-between',
                      gap: 8,
                    }}
                  >
                    <div style={{ cursor: 'pointer' }} onClick={() => setSelectedCard(card)}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                        <strong style={{ fontSize: 13 }}>{card.name}</strong>
                        <span style={{ color: 'var(--cat-element)', fontWeight: 800, fontSize: 12 }}>{card.formula}</span>
                      </div>
                      <div style={{ fontSize: 11, color: 'var(--card-meta-muted)', marginTop: 2 }}>
                        {card.chemicalClass} ·{' '}
                        {card.category === 'Element' ? `ATK ${card.baseAtk}/DEF ${card.baseDef}` : card.categoryLabelVi}
                      </div>
                      <div style={{ fontSize: 10.5, color: '#cfe6fc', marginTop: 4 }}>
                        Tối đa: <strong>{card.maxCopies}</strong> bản
                      </div>
                    </div>

                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                      <button
                        type="button"
                        className="btn btn-ghost btn-sm"
                        disabled={count <= 0}
                        onClick={() => adjustCardCount(card, -1)}
                      >
                        −
                      </button>
                      <span style={{ fontFamily: 'var(--font-mono)', fontWeight: 900, fontSize: 14 }}>
                        {count} / {card.maxCopies}
                      </span>
                      <button
                        type="button"
                        className="btn btn-primary btn-sm"
                        disabled={count >= card.maxCopies}
                        onClick={() => adjustCardCount(card, 1)}
                      >
                        +
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          {/* CỘT PHẢI: TÓM TẮT & KIỂM TRA BỘ BÀI */}
          <div className="lab-panel" style={{ position: 'sticky', top: 72 }}>
            <div className="lab-panel-header" style={{ marginBottom: 10 }}>
              <h3 className="section-title" style={{ fontSize: 17 }}>
                {editingDeckId === 'NEW' ? '✨ Tạo Bộ bài mới' : '✏️ Chỉnh sửa Bộ bài'}
              </h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setEditingDeckId(null)}>
                ← Quay lại
              </button>
            </div>

            <div className="form-group">
              <label className="form-label">Tên bộ bài</label>
              <input
                className="form-input"
                value={draftName}
                onChange={(e) => setDraftName(e.target.value)}
                placeholder="vd: Bộ Kim loại mạnh"
                maxLength={50}
              />
            </div>

            <div className="deck-counter-bar">
              <div className={`deck-counter-pill ${draftSummary.total === 40 ? 'ok' : 'bad'}`}>
                <div style={{ fontFamily: 'var(--font-mono)', fontSize: 16, fontWeight: 900 }}>{draftSummary.total}/40</div>
                <div style={{ fontSize: 10 }}>TỔNG LÁ</div>
              </div>
              <div className={`deck-counter-pill ${draftSummary.elements === 32 ? 'ok' : 'bad'}`}>
                <div style={{ fontFamily: 'var(--font-mono)', fontSize: 16, fontWeight: 900 }}>{draftSummary.elements}/32</div>
                <div style={{ fontSize: 10 }}>NGUYÊN TỐ</div>
              </div>
              <div className={`deck-counter-pill ${draftSummary.spells === 5 ? 'ok' : 'bad'}`}>
                <div style={{ fontFamily: 'var(--font-mono)', fontSize: 16, fontWeight: 900 }}>{draftSummary.spells}/5</div>
                <div style={{ fontSize: 10 }}>PHÉP/CB-∞</div>
              </div>
              <div className={`deck-counter-pill ${draftSummary.traps === 3 ? 'ok' : 'bad'}`}>
                <div style={{ fontFamily: 'var(--font-mono)', fontSize: 16, fontWeight: 900 }}>{draftSummary.traps}/3</div>
                <div style={{ fontSize: 10 }}>BẪY</div>
              </div>
            </div>

            {(draftSummary.errors.length > 0 || (serverValidation && !serverValidation.isValid)) && (
              <div className="error-banner" style={{ fontSize: 12 }}>
                {(serverValidation && !serverValidation.isValid ? serverValidation.errors : draftSummary.errors).map((e, i) => (
                  <div key={i}>• {e}</div>
                ))}
              </div>
            )}

            <div style={{ maxHeight: 270, overflowY: 'auto', marginBottom: 12, display: 'flex', flexDirection: 'column', gap: 5 }}>
              {Object.entries(draftCounts)
                .filter(([, q]) => q > 0)
                .map(([code, qty]) => {
                  const def = cardByCode.get(code);
                  if (!def) return null;
                  return (
                    <div
                      key={code}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        padding: '5px 8px',
                        borderRadius: 6,
                        background: 'rgba(10, 27, 56, 0.9)',
                        fontSize: 12,
                      }}
                    >
                      <span>
                        <strong>{def.formula}</strong> · {def.name} ({def.categoryLabelVi})
                      </span>
                      <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                        <button type="button" className="btn btn-ghost btn-sm" style={{ padding: '2px 7px' }} onClick={() => adjustCardCount(def, -1)}>
                          −
                        </button>
                        <strong style={{ fontFamily: 'var(--font-mono)' }}>×{qty}</strong>
                        <button
                          type="button"
                          className="btn btn-ghost btn-sm"
                          style={{ padding: '2px 7px' }}
                          disabled={qty >= def.maxCopies}
                          onClick={() => adjustCardCount(def, 1)}
                        >
                          +
                        </button>
                      </span>
                    </div>
                  );
                })}
            </div>

            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  const preset = decks.find((d) => d.isPreset);
                  if (preset) {
                    const seed: Record<string, number> = {};
                    for (const e of preset.entries) seed[e.cardCode] = e.quantity;
                    setDraftCounts(seed);
                  }
                }}
              >
                ↻ Điền mẫu chuẩn
              </button>
              <button type="button" className="btn btn-gold btn-sm" disabled={busy} onClick={() => void handleValidateOnServer()}>
                ✓ Kiểm tra hợp lệ
              </button>
              <button
                type="button"
                className="btn btn-success"
                style={{ flex: 1 }}
                disabled={busy || !draftSummary.isValid}
                onClick={() => void handleSaveDeck()}
              >
                {busy ? 'Đang lưu...' : '💾 Lưu Bộ bài 40 lá'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ============================================================ */}
      {/* TAB 2: BỘ SƯU TẬP MỞ KHÓA 188 HỢP CHẤT                        */}
      {/* ============================================================ */}
      {tab === 'collection' && (
        <>
          <div className="lab-panel" style={{ marginBottom: 16 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, flexWrap: 'wrap', marginBottom: 10 }}>
              <div>
                <h3 className="section-title" style={{ color: 'var(--cat-compound)', fontSize: 18 }}>
                  🧪 ĐÃ KHÁM PHÁ {unlockedCount} / {totalCompounds} HỢP CHẤT ({unlockPct}%)
                </h3>
                <p className="muted-text" style={{ marginTop: 4 }}>
                  Tất cả 188 Hợp chất đều có thể tổng hợp ngay trong trận đấu — tổng hợp thành công lần đầu sẽ tự động{' '}
                  <strong>mở khóa vĩnh viễn</strong> thẻ vào Bộ sưu tập cá nhân (không tự thêm vào bộ bài 40 lá).
                </p>
              </div>
              <input
                className="form-input"
                style={{ width: 240 }}
                placeholder="Tìm mã thẻ, tên chất đã mở..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
              />
            </div>

            <div className="progress-track" style={{ marginBottom: 12 }}>
              <div className="progress-fill" style={{ width: `${unlockPct}%` }} />
            </div>

            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
              {[
                { key: 'ALL', label: `Tất cả (${totalCompounds})` },
                { key: 'UNLOCKED', label: `🔓 Đã mở khóa (${unlockedCount})` },
                { key: 'LOCKED', label: `🔒 Chưa khám phá (${totalCompounds - unlockedCount})` },
              ].map((opt) => (
                <button
                  key={opt.key}
                  className={`tab-btn ${unlockFilter === opt.key ? 'active' : ''}`}
                  onClick={() => setUnlockFilter(opt.key as typeof unlockFilter)}
                >
                  {opt.label}
                </button>
              ))}

              {availableCompoundClasses.length > 0 && (
                <select
                  className="form-input"
                  style={{ width: 'auto', padding: '7px 10px' }}
                  value={classFilter}
                  onChange={(e) => setClassFilter(e.target.value)}
                >
                  <option value="ALL">Mọi phân loại chất đã mở</option>
                  {availableCompoundClasses.map((cls) => (
                    <option key={cls} value={cls}>
                      {cls}
                    </option>
                  ))}
                </select>
              )}
            </div>
          </div>

          <div className="catalog-grid">
            {filteredCollection.map((item) =>
              item.isUnlocked && item.card ? (
                <ChemCardFull
                  key={item.cardCode}
                  card={item.card}
                  quantityBadge={item.synthesisCount}
                  onClick={() => setSelectedCard(item.card!)}
                />
              ) : (
                <LockedCompoundCard
                  key={item.cardCode}
                  cardCode={item.cardCode}
                  sourceCardId={item.sourceCardId}
                />
              )
            )}
          </div>
        </>
      )}

      {/* ============================================================ */}
      {/* TAB 3: KHO THẺ MAIN DECK (36 LOẠI)                           */}
      {/* ============================================================ */}
      {tab === 'mainCards' && (
        <>
          <div className="lab-panel" style={{ marginBottom: 16, display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between' }}>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              {['ALL', 'Kim loại', 'Phi kim', 'Bài phép', 'Cân bằng nguyên tử', 'Bài bẫy', 'Thử thách hóa học'].map((cls) => (
                <button
                  key={cls}
                  className={`tab-btn ${classFilter === cls ? 'active' : ''}`}
                  onClick={() => setClassFilter(cls)}
                >
                  {cls === 'ALL' ? 'Tất cả (36)' : cls}
                </button>
              ))}
            </div>
            <input
              className="form-input"
              style={{ width: 240 }}
              placeholder="Tìm tên, ký hiệu (Fe, O, CB-∞)..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>

          <div className="catalog-grid">
            {mainDeckCards.map((card) => (
              <ChemCardFull
                key={card.cardCode}
                card={card}
                quantityBadge={card.maxCopies}
                onClick={() => setSelectedCard(card)}
              />
            ))}
          </div>
        </>
      )}

      {/* ============================================================ */}
      {/* TAB 4: TRA CỨU KIẾN THỨC THCS                                */}
      {/* ============================================================ */}
      {tab === 'knowledge' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div className="safety-banner">
            ⚠ Các phản ứng nguy hiểm (Na + H₂O, Cl₂, axit đặc...) chỉ học qua mô phỏng thẻ bài — tuyệt đối không tự thực hiện thí nghiệm.
          </div>
          {knowledge.map((k) => (
            <div key={k.id} className="lab-panel" style={{ padding: 16 }}>
              <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--cat-element)', marginBottom: 6 }}>
                {k.topic}
              </div>
              <p style={{ margin: '0 0 8px', fontSize: 14, lineHeight: 1.55 }}>
                <strong>Kiến thức cốt lõi THCS:</strong> {k.coreKnowledgeVi}
              </p>
              <p className="muted-text" style={{ fontSize: 13 }}>
                <strong>Cách đưa vào trò chơi:</strong> {k.gameApplicationVi}
              </p>
            </div>
          ))}
        </div>
      )}

      <CardDetailModal card={selectedCard} onClose={() => setSelectedCard(null)} />
    </div>
  );
}
