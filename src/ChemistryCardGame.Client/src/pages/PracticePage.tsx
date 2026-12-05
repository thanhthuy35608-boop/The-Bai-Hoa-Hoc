import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type { CustomDeckDto, SavedMatchSummaryDto } from '../types/api';

const MATCH_TIME_OPTIONS = [
  { value: 0, label: 'Không giới hạn (Mặc định)' },
  { value: 900, label: '15 phút' },
  { value: 1200, label: '20 phút' },
  { value: 1800, label: '30 phút' },
];

const TURN_TIME_OPTIONS = [
  { value: 30, label: '30 giây / lượt' },
  { value: 60, label: '60 giây / lượt (Chuẩn)' },
  { value: 90, label: '90 giây / lượt' },
  { value: 120, label: '120 giây / lượt' },
];

export function PracticePage() {
  const navigate = useNavigate();
  const [saves, setSaves] = useState<SavedMatchSummaryDto[]>([]);
  const [decks, setDecks] = useState<CustomDeckDto[]>([]);
  const [selectedDeckId, setSelectedDeckId] = useState<string>('');
  const [matchTimeSec, setMatchTimeSec] = useState<number>(0);
  const [turnTimeSec, setTurnTimeSec] = useState<number>(60);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const loadData = async () => {
    try {
      const [s, d] = await Promise.all([api.listSaves(), api.getMyDecks()]);
      setSaves(s);
      setDecks(d);
      const active = d.find((x) => x.isSelected && x.validation.isValid) || d.find((x) => x.validation.isValid);
      if (active) setSelectedDeckId(active.deckId);
    } catch {
      // ignore initial
    }
  };

  useEffect(() => {
    void loadData();
  }, []);

  const handleStartAi = async (difficulty: 'Easy' | 'Hard') => {
    setError(null);
    setBusy(true);
    audioService.startBgmOnInteraction();
    audioService.playSfx('matchStart');
    try {
      const match = await api.startPracticeAi(difficulty, {
        deckId: selectedDeckId || undefined,
        matchTimeLimitSeconds: matchTimeSec,
        turnTimeLimitSeconds: turnTimeSec,
      });
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${match.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể khởi tạo trận AI.');
    } finally {
      setBusy(false);
    }
  };

  const handleLoadSave = async (saveId: string) => {
    setError(null);
    setBusy(true);
    try {
      const match = await api.loadSave(saveId);
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${match.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Tệp lưu JSON bị hỏng hoặc không tương thích.');
    } finally {
      setBusy(false);
    }
  };

  const handleDeleteSave = async (saveId: string) => {
    await api.deleteSave(saveId);
    await loadData();
  };

  const validDecks = decks.filter((d) => d.validation.isValid);

  return (
    <div className="page-shell">
      {error && <div className="error-banner">{error}</div>}
      <div className="two-col-grid">
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-spell)' }}>
            🤖 LUYỆN TẬP ĐẤU AI (BỘ BÀI 40 LÁ CHUẨN)
          </h2>
          <p className="muted-text" style={{ margin: '8px 0 14px', lineHeight: 1.55 }}>
            Trận luyện AI cho phép tạm dừng &amp; lưu JSON, <strong>không làm lệch điểm Elo xếp hạng Online</strong>,
            nhưng vẫn <strong>mở khóa Hợp chất mới</strong> vào Bộ sưu tập khi bạn tổng hợp thành công!
          </p>

          {/* Cấu hình Bộ bài & Thời gian trước trận */}
          <div className="lab-panel" style={{ padding: 14, marginBottom: 16 }}>
            <div className="form-group" style={{ marginBottom: 10 }}>
              <label className="form-label" htmlFor="ai-deck">
                Bộ bài thi đấu (40 lá: 32 Nguyên tố + 5 Phép + 3 Bẫy)
              </label>
              <select
                id="ai-deck"
                className="form-input"
                value={selectedDeckId}
                onChange={(e) => setSelectedDeckId(e.target.value)}
              >
                {validDecks.map((d) => (
                  <option key={d.deckId} value={d.deckId}>
                    {d.isPreset ? '⭐ [Chuẩn] ' : '🛠️ [Tự chọn] '}
                    {d.name} ({d.validation.elementCount} NT · {d.validation.spellCount} Phép · {d.validation.trapCount} Bẫy)
                  </option>
                ))}
              </select>
            </div>

            <div className="two-col-grid" style={{ gap: 10 }}>
              <div className="form-group" style={{ marginBottom: 0 }}>
                <label className="form-label" htmlFor="ai-match-time">
                  Tổng thời gian trận
                </label>
                <select
                  id="ai-match-time"
                  className="form-input"
                  value={matchTimeSec}
                  onChange={(e) => setMatchTimeSec(Number(e.target.value))}
                >
                  {MATCH_TIME_OPTIONS.map((o) => (
                    <option key={o.value} value={o.value}>
                      {o.label}
                    </option>
                  ))}
                </select>
              </div>
              <div className="form-group" style={{ marginBottom: 0 }}>
                <label className="form-label" htmlFor="ai-turn-time">
                  Thời gian mỗi lượt
                </label>
                <select
                  id="ai-turn-time"
                  className="form-input"
                  value={turnTimeSec}
                  onChange={(e) => setTurnTimeSec(Number(e.target.value))}
                >
                  {TURN_TIME_OPTIONS.map((o) => (
                    <option key={o.value} value={o.value}>
                      {o.label}
                    </option>
                  ))}
                </select>
              </div>
            </div>
          </div>

          <div className="mode-cards">
            <button
              className="mode-card"
              style={{ padding: '15px 18px' }}
              disabled={busy}
              onClick={() => void handleStartAi('Easy')}
            >
              <div>
                <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--cat-spell)' }}>
                  🌱 AI Cơ bản (Có gợi ý Tổng hợp)
                </div>
                <div className="muted-text" style={{ marginTop: 4 }}>
                  Phù hợp người mới làm quen: bật gợi ý công thức hợp chất khi chọn nguyên liệu.
                </div>
              </div>
              <span className="btn btn-success btn-sm">Chơi ngay</span>
            </button>

            <button
              className="mode-card"
              style={{ padding: '15px 18px', borderColor: 'rgba(255, 229, 145, 0.6)' }}
              disabled={busy}
              onClick={() => void handleStartAi('Hard')}
            >
              <div>
                <div style={{ fontWeight: 800, fontSize: 16, color: 'var(--tier-gold)' }}>
                  🧠 Thử thách AI (Tắt gợi ý Tổng hợp)
                </div>
                <div className="muted-text" style={{ marginTop: 4 }}>
                  AI đánh chiến thuật cao, tắt gợi ý tự động để rèn trí nhớ phản ứng Hóa học THCS.
                </div>
              </div>
              <span className="btn btn-gold btn-sm">Thách đấu</span>
            </button>
          </div>
        </div>

        <div className="lab-panel">
          <div className="lab-panel-header">
            <h2 className="section-title">💾 BẢN LƯU TRẬN ĐẤU</h2>
          </div>

          {saves.length === 0 ? (
            <p className="muted-text">Chưa có bản lưu nào. Bạn có thể bấm nút 💾 Lưu trong trận đấu AI.</p>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {saves.map((s) => (
                <div
                  key={s.saveId}
                  className="lab-panel"
                  style={{ padding: 12, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}
                >
                  <div>
                    <div style={{ fontWeight: 800, fontSize: 14 }}>{s.saveName}</div>
                    <div className="muted-text" style={{ fontSize: 12 }}>
                      Lượt {s.turnNumber} · LP: {s.viewerLp} vs {s.opponentLp} · Schema v{s.schemaVersion}
                    </div>
                  </div>
                  <div style={{ display: 'flex', gap: 6 }}>
                    <button className="btn btn-primary btn-sm" disabled={busy} onClick={() => void handleLoadSave(s.saveId)}>
                      ▶ Tải tiếp
                    </button>
                    <button className="btn btn-danger btn-sm" disabled={busy} onClick={() => void handleDeleteSave(s.saveId)}>
                      ✕
                    </button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
