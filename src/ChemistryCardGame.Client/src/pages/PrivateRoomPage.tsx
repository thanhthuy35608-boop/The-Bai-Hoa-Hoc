import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, ApiError } from '../services/apiClient';
import { audioService } from '../services/audioService';
import type { CustomDeckDto } from '../types/api';

export function PrivateRoomPage() {
  const navigate = useNavigate();
  const [joinCode, setJoinCode] = useState('');
  const [decks, setDecks] = useState<CustomDeckDto[]>([]);
  const [deckId, setDeckId] = useState('');
  const [matchTimeSec, setMatchTimeSec] = useState(0);
  const [turnTimeSec, setTurnTimeSec] = useState(60);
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

  const handleCreate = async () => {
    setError(null);
    setBusy(true);
    audioService.playSfx('click');
    try {
      const room = await api.createRoom({
        matchTimeLimitSeconds: matchTimeSec,
        turnTimeLimitSeconds: turnTimeSec,
        deckId: deckId || undefined,
      });
      navigate(`/dau-tri-the-bai-hoa-hoc/phong-rieng/${room.roomCode}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể tạo phòng riêng.');
    } finally {
      setBusy(false);
    }
  };

  const handleJoin = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setBusy(true);
    audioService.playSfx('click');
    try {
      const room = await api.joinRoom(joinCode.trim().toUpperCase(), deckId || undefined);
      navigate(`/dau-tri-the-bai-hoa-hoc/phong-rieng/${room.roomCode}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể vào phòng.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="page-shell">
      {error && <div className="error-banner">{error}</div>}

      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="form-group" style={{ marginBottom: 0 }}>
          <label className="form-label" htmlFor="room-deck">
            Bộ bài 40 lá bạn mang vào phòng
          </label>
          <select id="room-deck" className="form-input" value={deckId} onChange={(e) => setDeckId(e.target.value)}>
            {decks.map((d) => (
              <option key={d.deckId} value={d.deckId}>
                {d.isPreset ? '⭐ [Chuẩn] ' : '🛠️ [Tự chọn] '}
                {d.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      <div className="two-col-grid">
        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-compound)', marginBottom: 14 }}>
            🔑 TẠO PHÒNG RIÊNG MỚI
          </h2>

          <div className="two-col-grid" style={{ gap: 10, marginBottom: 16 }}>
            <div className="form-group" style={{ marginBottom: 0 }}>
              <label className="form-label" htmlFor="room-match-time">
                Tổng thời gian trận
              </label>
              <select
                id="room-match-time"
                className="form-input"
                value={matchTimeSec}
                onChange={(e) => setMatchTimeSec(Number(e.target.value))}
              >
                <option value={0}>Không giới hạn</option>
                <option value={900}>15 phút</option>
                <option value={1200}>20 phút</option>
                <option value={1800}>30 phút</option>
              </select>
            </div>
            <div className="form-group" style={{ marginBottom: 0 }}>
              <label className="form-label" htmlFor="room-turn-time">
                Thời gian mỗi lượt
              </label>
              <select
                id="room-turn-time"
                className="form-input"
                value={turnTimeSec}
                onChange={(e) => setTurnTimeSec(Number(e.target.value))}
              >
                <option value={30}>30 giây</option>
                <option value={60}>60 giây (Chuẩn)</option>
                <option value={90}>90 giây</option>
                <option value={120}>120 giây</option>
              </select>
            </div>
          </div>

          <button className="btn btn-purple" disabled={busy} onClick={() => void handleCreate()}>
            {busy ? 'Đang tạo...' : '+ Tạo phòng riêng 1v1'}
          </button>
        </div>

        <div className="lab-panel">
          <h2 className="section-title" style={{ color: 'var(--cat-element)', marginBottom: 14 }}>
            🚪 VÀO PHÒNG BẰNG MÃ 6 KÝ TỰ
          </h2>
          <p className="muted-text" style={{ marginBottom: 14 }}>
            Nhập mã phòng do chủ phòng gửi. Trước khi bấm Sẵn sàng, bạn có thể xem cấu hình thời gian và đổi bộ bài 40 lá.
          </p>
          <form onSubmit={(e) => void handleJoin(e)} style={{ display: 'flex', gap: 10 }}>
            <input
              className="form-input"
              style={{ flex: 1, fontFamily: 'var(--font-mono)', fontSize: 18, textTransform: 'uppercase', letterSpacing: '0.15em' }}
              placeholder="VD: K7M4P9"
              value={joinCode}
              onChange={(e) => setJoinCode(e.target.value.toUpperCase())}
              maxLength={10}
              required
            />
            <button type="submit" className="btn btn-primary" disabled={busy || joinCode.trim().length < 4}>
              Vào phòng →
            </button>
          </form>
        </div>
      </div>
    </div>
  );
}
