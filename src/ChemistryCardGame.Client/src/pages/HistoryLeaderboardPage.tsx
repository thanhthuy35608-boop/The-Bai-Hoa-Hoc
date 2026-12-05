import { useEffect, useState } from 'react';
import { api, resolveAvatarSrc } from '../services/apiClient';
import type { ActionLogEntryDto, LeaderboardEntryDto, MatchHistoryEntryDto, PlayerProfileDto } from '../types/api';

const TIER_GROUPS = [
  { key: 'ALL', label: 'Tất cả Hạng' },
  { key: 'Giáo Sư', label: '👑 Giáo Sư' },
  { key: 'Kim Cương', label: '💎 Kim Cương' },
  { key: 'Bạch Kim', label: '💠 Bạch Kim' },
  { key: 'Vàng', label: '🥇 Vàng' },
  { key: 'Bạc', label: '🥈 Bạc' },
  { key: 'Đồng', label: '🥉 Đồng' },
];

export function HistoryLeaderboardPage({ profile }: { profile: PlayerProfileDto }) {
  const [tab, setTab] = useState<'leaderboard' | 'history'>('leaderboard');
  const [leaderboard, setLeaderboard] = useState<LeaderboardEntryDto[]>([]);
  const [history, setHistory] = useState<MatchHistoryEntryDto[]>([]);
  const [search, setSearch] = useState('');
  const [tierGroup, setTierGroup] = useState('ALL');
  const [selectedLogs, setSelectedLogs] = useState<{ entry: MatchHistoryEntryDto; logs: ActionLogEntryDto[] } | null>(null);

  useEffect(() => {
    void api.getHistory().then(setHistory);
  }, []);

  useEffect(() => {
    const t = window.setTimeout(() => {
      void api.getLeaderboard({ limit: 100, search: search.trim() || undefined, tierGroup }).then(setLeaderboard);
    }, 180);
    return () => window.clearTimeout(t);
  }, [search, tierGroup]);

  const openReplayLog = async (matchId: string) => {
    const detail = await api.getHistoryDetail(matchId);
    setSelectedLogs(detail);
  };

  const myRow = leaderboard.find((r) => r.playerId === profile.playerId);
  const top3 = !search.trim() && tierGroup === 'ALL' ? leaderboard.slice(0, 3) : [];
  const podiumOrder = top3.length >= 3 ? [top3[1], top3[0], top3[2]] : top3;
  const rankProgressPct =
    profile.nextRankMinRating && profile.nextRankMinRating > profile.rating
      ? Math.max(6, Math.min(99, Math.round((profile.rating / profile.nextRankMinRating) * 100)))
      : 100;

  return (
    <div className="page-shell">
      <div className="lab-panel" style={{ marginBottom: 18 }}>
        <div className="lab-panel-header">
          <div>
            <h2 className="section-title">🏆 BẢNG XẾP HẠNG CHÍNH THỨC &amp; LỊCH SỬ TRẬN</h2>
            <p className="muted-text" style={{ marginTop: 4 }}>
              100% dữ liệu thật từ hệ thống. Elo xếp hạng chỉ tính từ trận Online (Đấu nhanh / Phòng riêng) — Luyện AI
              không làm lệch BXH. Thông tin Trường/Lớp/Năm sinh được bảo mật tuyệt đối.
            </p>
          </div>
          <div className="tabs-row" style={{ marginBottom: 0 }}>
            <button className={`tab-btn ${tab === 'leaderboard' ? 'active' : ''}`} onClick={() => setTab('leaderboard')}>
              🏆 Bảng xếp hạng ({leaderboard.length})
            </button>
            <button className={`tab-btn ${tab === 'history' ? 'active' : ''}`} onClick={() => setTab('history')}>
              📜 Lịch sử của tôi ({history.length})
            </button>
          </div>
        </div>

        {/* Vị trí & tiến độ thăng hạng cá nhân */}
        <div
          className="lab-panel"
          style={{
            padding: 14,
            borderColor: profile.rankColorHex || 'var(--hud-rank-gold)',
            background: 'rgba(10, 27, 56, 0.92)',
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 12, flexWrap: 'wrap', marginBottom: 8 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <img
                src={resolveAvatarSrc(profile.avatarKey)}
                alt={profile.displayName}
                width={42}
                height={42}
                style={{ borderRadius: '50%', objectFit: 'cover', border: '2px solid var(--cat-element)' }}
              />
              <div>
                <div style={{ fontWeight: 800, fontSize: 15 }}>
                  Hạng của bạn:{' '}
                  <span style={{ color: profile.rankColorHex || 'var(--hud-rank-gold)' }}>
                    {profile.rankIcon} {profile.rankTier}
                  </span>{' '}
                  {myRow ? `(#${myRow.position})` : ''}
                </div>
                <div className="muted-text" style={{ fontSize: 12 }}>
                  Elo: <strong style={{ color: '#fff' }}>{profile.rating}</strong> · Trận Online:{' '}
                  <strong>{profile.rankedMatchesPlayed}</strong> · Thắng Online:{' '}
                  <strong style={{ color: 'var(--cat-spell)' }}>{profile.rankedWins}</strong> · Chuỗi thắng:{' '}
                  <strong>{profile.currentWinStreak}</strong>
                </div>
              </div>
            </div>
            <span className="brand-badge">
              {profile.nextRankName
                ? `Mục tiêu kế tiếp: ${profile.nextRankName} (từ ${profile.nextRankMinRating} Elo)`
                : '👑 Đã đạt bậc cao nhất: Giáo Sư'}
            </span>
          </div>
          <div className="progress-track">
            <div className="progress-fill" style={{ width: `${rankProgressPct}%` }} />
          </div>
        </div>
      </div>

      {tab === 'leaderboard' ? (
        <div className="lab-panel">
          {/* Thanh tìm kiếm & lọc theo bậc hạng */}
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, flexWrap: 'wrap', marginBottom: 16 }}>
            <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
              {TIER_GROUPS.map((g) => (
                <button
                  key={g.key}
                  className={`tab-btn ${tierGroup === g.key ? 'active' : ''}`}
                  style={{ padding: '6px 10px', fontSize: 12 }}
                  onClick={() => setTierGroup(g.key)}
                >
                  {g.label}
                </button>
              ))}
            </div>
            <input
              className="form-input"
              style={{ width: 230 }}
              placeholder="Tìm tên người chơi..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
            />
          </div>

          {/* BỤC VINH DANH TOP 3 */}
          {podiumOrder.length > 0 && (
            <div className="podium-grid">
              {podiumOrder.map((entry) => {
                const rankClass = entry.position === 1 ? 'rank-1' : entry.position === 2 ? 'rank-2' : 'rank-3';
                const medal = entry.position === 1 ? '👑 TOP 1' : entry.position === 2 ? '🥈 TOP 2' : '🥉 TOP 3';
                return (
                  <div
                    key={entry.playerId}
                    className={`podium-card ${rankClass}`}
                    style={{ color: entry.rankColorHex || '#ffd966' }}
                  >
                    <div style={{ fontSize: 12, fontWeight: 900, letterSpacing: '0.06em' }}>{medal}</div>
                    <img
                      className="podium-avatar"
                      src={resolveAvatarSrc(entry.avatarKey)}
                      alt={entry.displayName}
                    />
                    <div style={{ fontWeight: 900, fontSize: 16, color: '#fff' }}>{entry.displayName}</div>
                    <div style={{ fontWeight: 800, fontSize: 13 }}>
                      {entry.rankIcon} {entry.rankTier}
                    </div>
                    <div style={{ fontFamily: 'var(--font-mono)', fontSize: 20, fontWeight: 900, color: '#fff' }}>
                      {entry.rating} Elo
                    </div>
                    <div style={{ fontSize: 11.5, color: '#d0e6fa' }}>
                      Tỷ lệ thắng: <strong>{entry.winRate}%</strong> · Chuỗi: <strong>{entry.currentWinStreak}</strong>
                    </div>
                  </div>
                );
              })}
            </div>
          )}

          {leaderboard.length === 0 ? (
            <p className="muted-text" style={{ textAlign: 'center', padding: 28 }}>
              Không tìm thấy người chơi phù hợp với bộ lọc hiện tại.
            </p>
          ) : (
            <div style={{ overflowX: 'auto' }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th>#</th>
                    <th>Người chơi</th>
                    <th>Cấp bậc</th>
                    <th>Elo</th>
                    <th>Trận Online / Tổng</th>
                    <th>Tỷ lệ thắng</th>
                    <th>Thắng / Thua / Hòa</th>
                    <th>Chuỗi thắng</th>
                  </tr>
                </thead>
                <tbody>
                  {leaderboard.map((row) => (
                    <tr key={row.playerId} className={row.playerId === profile.playerId ? 'me-row' : ''}>
                      <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 800, color: 'var(--hud-rank-gold)' }}>
                        #{row.position}
                      </td>
                      <td>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 9 }}>
                          <img
                            src={resolveAvatarSrc(row.avatarKey)}
                            alt={row.displayName}
                            width={30}
                            height={30}
                            style={{ borderRadius: '50%', objectFit: 'cover', border: '1.5px solid var(--cat-element)' }}
                          />
                          <span style={{ fontWeight: 700 }}>
                            {row.displayName}
                            {row.playerId === profile.playerId && (
                              <span className="brand-badge" style={{ marginLeft: 6 }}>
                                Bạn
                              </span>
                            )}
                          </span>
                        </div>
                      </td>
                      <td style={{ color: row.rankColorHex || 'var(--hud-rank-gold)', fontWeight: 800 }}>
                        {row.rankIcon} {row.rankTier}
                      </td>
                      <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 800 }}>{row.rating}</td>
                      <td style={{ fontFamily: 'var(--font-mono)' }}>
                        {row.rankedMatchesPlayed} / {row.matchesPlayed}
                      </td>
                      <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 700, color: 'var(--cat-spell)' }}>
                        {row.winRate}%
                      </td>
                      <td>
                        <span style={{ color: 'var(--cat-spell)' }}>{row.wins}W</span> /{' '}
                        <span style={{ color: '#ff9692' }}>{row.losses}L</span> / {row.draws}D
                      </td>
                      <td style={{ fontFamily: 'var(--font-mono)', fontWeight: 700 }}>
                        {row.currentWinStreak > 0 ? `🔥 ${row.currentWinStreak}` : '0'}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}

          <div className="safety-banner" style={{ marginTop: 16 }}>
            Hệ bậc xếp hạng chuẩn: <strong>Đồng III–I</strong> (&lt;1150) → <strong>Bạc III–I</strong> (1150–1399) →{' '}
            <strong>Vàng III–I</strong> (1400–1699) → <strong>Bạch Kim III–I</strong> (1700–2019) →{' '}
            <strong>Kim Cương III–I</strong> (2020–2399) → <strong>👑 Giáo Sư</strong> (≥2400 Elo, ≥40 trận Online, tỷ lệ thắng ≥65%).
          </div>
        </div>
      ) : (
        <div className="lab-panel">
          {history.length === 0 ? (
            <p className="muted-text" style={{ padding: 20 }}>
              Chưa có trận đấu hoàn thành nào trong lịch sử.
            </p>
          ) : (
            <div style={{ overflowX: 'auto' }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Chế độ</th>
                    <th>Đối đầu</th>
                    <th>LP Cuối</th>
                    <th>Số lượt</th>
                    <th>Kết quả</th>
                    <th>Nhật ký</th>
                  </tr>
                </thead>
                <tbody>
                  {history.map((h) => (
                    <tr key={h.matchId}>
                      <td>{h.mode}</td>
                      <td>
                        {h.player1Name} vs {h.player2Name}
                      </td>
                      <td style={{ fontFamily: 'var(--font-mono)' }}>
                        {h.finalLpP1} – {h.finalLpP2}
                      </td>
                      <td>{h.totalTurns}</td>
                      <td style={{ fontWeight: 700, color: h.winnerName ? 'var(--cat-spell)' : 'var(--hud-turn-gold)' }}>
                        {h.winnerName ? `Thắng: ${h.winnerName}` : 'Hòa'}
                      </td>
                      <td>
                        <button className="btn btn-ghost btn-sm" onClick={() => void openReplayLog(h.matchId)}>
                          Xem log
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {selectedLogs && (
        <div className="modal-backdrop" onClick={() => setSelectedLogs(null)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <div>
                <h3 className="section-title">
                  📜 Nhật ký trận: {selectedLogs.entry.player1Name} vs {selectedLogs.entry.player2Name}
                </h3>
                <p className="muted-text">
                  LP cuối: {selectedLogs.entry.finalLpP1} – {selectedLogs.entry.finalLpP2} ·{' '}
                  {selectedLogs.entry.totalTurns} lượt
                </p>
              </div>
              <button className="btn btn-ghost btn-sm" onClick={() => setSelectedLogs(null)}>
                ✕ Đóng
              </button>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6, maxHeight: 420, overflowY: 'auto' }}>
              {selectedLogs.logs.map((l) => (
                <div
                  key={l.sequenceNumber}
                  style={{ fontSize: 13, padding: '6px 10px', background: 'var(--bg-card-formula)', borderRadius: 6 }}
                >
                  <strong style={{ color: 'var(--hud-turn-gold)' }}>[Lượt {l.turnNumber}]</strong> {l.summaryVi}
                </div>
              ))}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
