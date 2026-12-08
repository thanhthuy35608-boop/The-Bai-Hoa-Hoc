import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { signalRClient } from '../services/signalRClient';
import type { CustomDeckDto, MatchmakingStatusDto, PlayerProfileDto } from '../types/api';

export function MatchmakingPage({ profile }: { profile: PlayerProfileDto }) {
  const navigate = useNavigate();
  const [status, setStatus] = useState<MatchmakingStatusDto | null>(null);
  const [decks, setDecks] = useState<CustomDeckDto[]>([]);
  const [deckId, setDeckId] = useState('');
  const [matchTimeSec, setMatchTimeSec] = useState(0);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    void api.getMyDecks().then((list) => {
      const valid = list.filter((d) => d.validation.isValid);
      setDecks(valid);
      const active = valid.find((x) => x.isSelected) || valid[0];
      if (active) setDeckId(active.deckId);
    });
  }, []);

  useEffect(() => {
    void api.getQueueStatus().then((s) => {
      setStatus(s);
      if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
    });

    const offFound = signalRClient.onMatchFound(({ matchId }) => {
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${matchId}`);
    });

    const poll = window.setInterval(() => {
      void api.getQueueStatus().then((s) => {
        setStatus(s);
        if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
      });
    }, 2000);

    return () => {
      offFound();
      window.clearInterval(poll);
    };
  }, [navigate]);

  const handleJoin = async () => {
    setError(null);
    setBusy(true);
    try {
      const s = await api.joinQueue({
        deckId: deckId || undefined,
        matchTimeLimitSeconds: matchTimeSec,
        turnTimeLimitSeconds: 60,
      });
      setStatus(s);
      if (s.matchedMatchId) navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${s.matchedMatchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể vào hàng đợi ghép trận.');
    } finally {
      setBusy(false);
    }
  };

  const handleCancel = async () => {
    setError(null);
    setBusy(true);
    try {
      const s = await api.cancelQueue();
      setStatus(s);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể hủy ghép trận.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ maxWidth: 700, margin: '0 auto' }}>
        <div style={{ textAlign: 'center', marginBottom: 18 }}>
          <h2 className="section-title">⚡ ĐẤU NHANH 1V1 ONLINE (XẾP HẠNG)</h2>
          <p className="muted-text" style={{ marginTop: 6 }}>
            Hạng hiện tại: <strong style={{ color: profile.rankColorHex || 'var(--hud-rank-gold)' }}>{profile.rankIcon} {profile.rankTier} ({profile.rating} Elo)</strong> ·
            Mặc định chuẩn <strong>60s / lượt</strong>, tắt gợi ý tổng hợp và cập nhật Elo công bằng.
          </p>
        </div>

        {error && <div className="error-banner">{error}</div>}

        {!status?.inQueue && (
          <div className="lab-panel" style={{ padding: 14, marginBottom: 18 }}>
            <div className="form-group" style={{ marginBottom: 10 }}>
              <label className="form-label" htmlFor="qm-deck">
                Bộ bài 40 lá mang vào trận
              </label>
              <select id="qm-deck" className="form-input" value={deckId} onChange={(e) => setDeckId(e.target.value)}>
                {decks.map((d) => (
                  <option key={d.deckId} value={d.deckId}>
                    {d.isPreset ? '⭐ [Chuẩn] ' : '🛠️ [Tự chọn] '}
                    {d.name}
                  </option>
                ))}
              </select>
            </div>
            <div className="two-col-grid" style={{ gap: 10 }}>
              <div className="form-group" style={{ marginBottom: 0 }}>
                <label className="form-label">Tổng thời gian trận</label>
                <select className="form-input" value={matchTimeSec} onChange={(e) => setMatchTimeSec(Number(e.target.value))}>
                  <option value={0}>Không giới hạn</option>
                  <option value={900}>15 phút</option>
                  <option value={1200}>20 phút</option>
                  <option value={1800}>30 phút</option>
                </select>
              </div>
              <div className="form-group" style={{ marginBottom: 0 }}>
                <label className="form-label">Thời gian mỗi lượt (Đấu nhanh 1v1)</label>
                <div
                  className="form-input"
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    background: 'rgba(13, 39, 77, 0.78)',
                    borderColor: 'rgba(92, 212, 255, 0.45)',
                    color: '#a8ecff',
                    fontWeight: 800,
                    cursor: 'default',
                  }}
                  title="Đấu nhanh 1v1 Online cố định 60 giây mỗi lượt để ghép trận công bằng"
                >
                  <span>⏱ 60 giây / lượt</span>
                  <span style={{ fontSize: 11, color: '#ffe680' }}>🔒 Cố định</span>
                </div>
              </div>
            </div>
          </div>
        )}

        <div style={{ textAlign: 'center' }}>
          {status?.inQueue ? (
            <div className="lab-panel" style={{ borderColor: 'var(--cat-element)' }}>
              <div style={{ fontSize: 18, fontWeight: 800, color: 'var(--cat-element)' }}>
                🔍 Đang tìm đối thủ xứng tầm...
              </div>
              <div style={{ fontFamily: 'var(--font-mono)', fontSize: 30, fontWeight: 800, margin: '10px 0' }}>
                {status.waitSeconds}s
              </div>
              <p className="muted-text">
                Biên độ ghép hiện tại: <strong>±{status.currentSearchRange} Elo</strong>
              </p>
              <button className="btn btn-danger" style={{ marginTop: 14 }} disabled={busy} onClick={() => void handleCancel()}>
                ✕ Hủy tìm trận
              </button>
            </div>
          ) : (
            <button
              className="btn btn-primary"
              style={{ padding: '14px 30px', fontSize: 15 }}
              disabled={busy}
              onClick={() => void handleJoin()}
            >
              ⚡ Bắt đầu tìm trận 1v1 Online
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
