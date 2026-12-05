import { useState, type ChangeEvent, type FormEvent } from 'react';
import type { AudioSettingsDto, PlayerProfileDto, PlayerRole } from '../types/api';
import { api, ApiError, resolveAvatarSrc, saveStoredProfile } from '../services/apiClient';
import { audioService } from '../services/audioService';

async function resizeImageToDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    if (!['image/png', 'image/jpeg', 'image/webp', 'image/gif'].includes(file.type)) {
      reject(new Error('Chỉ hỗ trợ ảnh định dạng PNG, JPG, WebP hoặc GIF.'));
      return;
    }
    if (file.size > 4 * 1024 * 1024) {
      reject(new Error('Ảnh quá lớn (vui lòng chọn ảnh dưới 4 MB).'));
      return;
    }
    const reader = new FileReader();
    reader.onerror = () => reject(new Error('Không thể đọc tệp ảnh.'));
    reader.onload = () => {
      const img = new Image();
      img.onerror = () => reject(new Error('Tệp ảnh bị lỗi hoặc không hợp lệ.'));
      img.onload = () => {
        const size = 240;
        const canvas = document.createElement('canvas');
        canvas.width = size;
        canvas.height = size;
        const ctx = canvas.getContext('2d');
        if (!ctx) {
          reject(new Error('Trình duyệt không hỗ trợ xử lý ảnh.'));
          return;
        }
        const minSide = Math.min(img.width, img.height);
        const sx = (img.width - minSide) / 2;
        const sy = (img.height - minSide) / 2;
        ctx.drawImage(img, sx, sy, minSide, minSide, 0, 0, size, size);
        const dataUrl = canvas.toDataURL('image/jpeg', 0.82);
        resolve(dataUrl);
      };
      img.src = String(reader.result);
    };
    reader.readAsDataURL(file);
  });
}

export function ProfilePage({
  profile,
  onProfileUpdated,
}: {
  profile: PlayerProfileDto;
  onProfileUpdated: (p: PlayerProfileDto) => void;
}) {
  const [displayName, setDisplayName] = useState(profile.displayName);
  const [avatarKey, setAvatarKey] = useState(profile.avatarKey || 'avatar-player');
  const [role, setRole] = useState<PlayerRole>(profile.role || 'Student');
  const [schoolName, setSchoolName] = useState(profile.schoolName || '');
  const [className, setClassName] = useState(profile.className || '');
  const [birthYear, setBirthYear] = useState(profile.birthYear ? String(profile.birthYear) : '');

  const [audioSettings, setAudioSettings] = useState<AudioSettingsDto>(() => audioService.getSettings());
  const [msg, setMsg] = useState<string | null>(null);
  const [audioMsg, setAudioMsg] = useState<string | null>(null);
  const [err, setErr] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const handleUploadAvatar = async (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setErr(null);
    setMsg(null);
    try {
      const dataUrl = await resizeImageToDataUrl(file);
      setAvatarKey(dataUrl);
      setMsg('Đã tải trước ảnh đại diện mới — nhấn "Cập nhật Hồ sơ" để lưu vĩnh viễn.');
    } catch (ex) {
      setErr(ex instanceof Error ? ex.message : 'Không thể xử lý ảnh đại diện.');
    }
  };

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    setMsg(null);
    setErr(null);

    const parsedYear = birthYear.trim() ? Number(birthYear.trim()) : null;
    if (birthYear.trim() && (Number.isNaN(parsedYear) || !Number.isInteger(parsedYear))) {
      setErr('Năm sinh phải là một số nguyên hợp lệ (vd: 2012).');
      return;
    }

    setBusy(true);
    try {
      const updated = await api.updateProfile({
        displayName,
        avatarKey,
        role,
        schoolName: schoolName.trim() || null,
        className: className.trim() || null,
        birthYear: parsedYear,
      });
      saveStoredProfile(updated);
      onProfileUpdated(updated);
      setMsg('Đã lưu hồ sơ cá nhân thành công!');
      audioService.playSfx('click');
    } catch (ex) {
      setErr(ex instanceof ApiError ? ex.message : 'Không thể cập nhật hồ sơ.');
    } finally {
      setBusy(false);
    }
  };

  const handleUpdateAudio = async (next: AudioSettingsDto) => {
    setAudioSettings(next);
    audioService.applySettings(next);
    if (!next.masterMuted && next.sfxEnabled) {
      audioService.playSfx('click');
    }
    setAudioMsg(null);
    try {
      const updated = await api.updateAudio(next);
      saveStoredProfile(updated);
      onProfileUpdated(updated);
      setAudioMsg('Đã lưu cài đặt âm thanh.');
    } catch {
      setAudioMsg('Đã lưu cài đặt âm thanh trên trình duyệt.');
    }
  };

  const totalWinRate = profile.matchesPlayed > 0 ? Math.round((profile.wins / profile.matchesPlayed) * 100) : 0;
  const rankedWinRate =
    profile.rankedMatchesPlayed > 0 ? Math.round((profile.rankedWins / profile.rankedMatchesPlayed) * 100) : 0;
  const aiWinRate = profile.aiMatchesPlayed > 0 ? Math.round((profile.aiWins / profile.aiMatchesPlayed) * 100) : 0;
  const unlockPct = Math.round(
    (profile.unlockedCompoundCount / Math.max(1, profile.totalCompoundCount || 188)) * 100
  );
  const rankProgressPct =
    profile.nextRankMinRating && profile.nextRankMinRating > profile.rating
      ? Math.max(5, Math.min(99, Math.round((profile.rating / profile.nextRankMinRating) * 100)))
      : 100;

  return (
    <div className="page-shell">
      <div className="two-col-grid">
        {/* CỘT TRÁI: CHỈNH SỬA HỒ SƠ CÁ NHÂN */}
        <div className="lab-panel">
          <div className="lab-panel-header">
            <h2 className="section-title">👤 HỒ SƠ NGƯỜI CHƠI</h2>
            <span className="brand-badge">@{profile.username}</span>
          </div>

          {msg && <div className="success-banner">{msg}</div>}
          {err && <div className="error-banner">{err}</div>}

          <form onSubmit={(e) => void handleSave(e)}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 14, marginBottom: 16 }}>
              <img
                src={resolveAvatarSrc(avatarKey)}
                alt={displayName}
                width={72}
                height={72}
                style={{
                  borderRadius: 14,
                  objectFit: 'cover',
                  border: '2.5px solid var(--cat-element)',
                  background: '#0a1b3b',
                }}
              />
              <div style={{ flex: 1 }}>
                <div className="form-label" style={{ marginBottom: 6 }}>
                  Ảnh đại diện (Chọn sẵn hoặc tải ảnh từ máy)
                </div>
                <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                  {['avatar-player', 'avatar-opponent'].map((key) => (
                    <button
                      key={key}
                      type="button"
                      className={`btn btn-sm ${avatarKey === key ? 'btn-primary' : 'btn-ghost'}`}
                      onClick={() => setAvatarKey(key)}
                    >
                      {key === 'avatar-player' ? 'Hóa học Xanh' : 'Hóa học Đỏ'}
                    </button>
                  ))}
                  <label className="btn btn-purple btn-sm" style={{ cursor: 'pointer' }}>
                    📷 Tải ảnh lên
                    <input
                      type="file"
                      accept="image/png,image/jpeg,image/webp,image/gif"
                      style={{ display: 'none' }}
                      onChange={(e) => void handleUploadAvatar(e)}
                    />
                  </label>
                </div>
              </div>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="prof-display">
                Tên hiển thị (Công khai trong trận &amp; BXH)
              </label>
              <input
                id="prof-display"
                className="form-input"
                value={displayName}
                onChange={(e) => setDisplayName(e.target.value)}
                required
                minLength={2}
                maxLength={32}
              />
            </div>

            <div className="two-col-grid" style={{ gap: 12 }}>
              <div className="form-group">
                <label className="form-label" htmlFor="prof-role">
                  Vai trò
                </label>
                <select
                  id="prof-role"
                  className="form-input"
                  value={role}
                  onChange={(e) => setRole(e.target.value as PlayerRole)}
                >
                  <option value="Student">Học sinh</option>
                  <option value="Teacher">Giáo viên</option>
                </select>
              </div>

              <div className="form-group">
                <label className="form-label" htmlFor="prof-year">
                  Năm sinh (Riêng tư)
                </label>
                <input
                  id="prof-year"
                  type="number"
                  className="form-input"
                  placeholder="vd: 2012"
                  min={1940}
                  max={new Date().getFullYear() - 5}
                  value={birthYear}
                  onChange={(e) => setBirthYear(e.target.value)}
                />
              </div>
            </div>

            <div className="two-col-grid" style={{ gap: 12 }}>
              <div className="form-group">
                <label className="form-label" htmlFor="prof-school">
                  Trường học (Riêng tư)
                </label>
                <input
                  id="prof-school"
                  className="form-input"
                  placeholder="vd: THCS Nguyễn Du"
                  maxLength={100}
                  value={schoolName}
                  onChange={(e) => setSchoolName(e.target.value)}
                />
              </div>

              <div className="form-group">
                <label className="form-label" htmlFor="prof-class">
                  {role === 'Teacher' ? 'Tổ bộ môn / Lớp phụ trách' : 'Lớp học (Riêng tư)'}
                </label>
                <input
                  id="prof-class"
                  className="form-input"
                  placeholder={role === 'Teacher' ? 'vd: Tổ Hóa - KHTN' : 'vd: 8A2'}
                  maxLength={40}
                  value={className}
                  onChange={(e) => setClassName(e.target.value)}
                />
              </div>
            </div>

            <div className="safety-banner" style={{ marginBottom: 14 }}>
              🔒 Quyền riêng tư: Trường học, Lớp học và Năm sinh chỉ hiển thị trong trang Hồ sơ cá nhân của bạn — tuyệt
              đối không hiển thị công khai trên Bảng xếp hạng.
            </div>

            <button type="submit" className="btn btn-primary" disabled={busy}>
              {busy ? 'Đang lưu...' : '💾 Cập nhật Hồ sơ'}
            </button>
          </form>
        </div>

        {/* CỘT PHẢI: HẠNG, TIẾN ĐỘ THĂNG HẠNG & THỐNG KÊ TÁCH BẠCH ONLINE / AI */}
        <div className="lab-panel" style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <h2 className="section-title">🏅 CẤP BẬC &amp; THỐNG KÊ THÀNH TÍCH</h2>

          <div
            className="lab-panel"
            style={{
              padding: 14,
              borderColor: profile.rankColorHex || 'var(--hud-rank-gold)',
              background: 'rgba(10, 27, 56, 0.92)',
            }}
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
              <div>
                <div style={{ fontSize: 20, fontWeight: 900, color: profile.rankColorHex || 'var(--hud-rank-gold)' }}>
                  {profile.rankIcon} {profile.rankTier}
                </div>
                <div className="muted-text" style={{ fontSize: 12 }}>
                  Điểm Elo Xếp hạng: <strong style={{ color: '#fff' }}>{profile.rating}</strong> · Chuỗi thắng:{' '}
                  <strong style={{ color: 'var(--cat-spell)' }}>{profile.currentWinStreak}</strong> (Tốt nhất:{' '}
                  {profile.bestWinStreak})
                </div>
              </div>
              <span className="brand-badge">
                {profile.nextRankName ? `Kế tiếp: ${profile.nextRankName} (${profile.nextRankMinRating})` : 'HẠNG CAO NHẤT'}
              </span>
            </div>
            <div className="progress-track">
              <div className="progress-fill" style={{ width: `${rankProgressPct}%` }} />
            </div>
          </div>

          <div className="stat-grid" style={{ gridTemplateColumns: 'repeat(2, 1fr)' }}>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--cat-element)' }}>
                {profile.rankedMatchesPlayed} trận
              </div>
              <div className="stat-label">
                Đấu Online ({profile.rankedWins}W / {profile.rankedLosses}L / {profile.rankedDraws}D · {rankedWinRate}%)
              </div>
            </div>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>
                {profile.aiMatchesPlayed} trận
              </div>
              <div className="stat-label">
                Luyện AI ({profile.aiWins}W / {profile.aiLosses}L · {aiWinRate}%) — Không tính Elo
              </div>
            </div>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--hud-rank-gold)' }}>
                {profile.matchesPlayed} ({totalWinRate}%)
              </div>
              <div className="stat-label">
                Tổng tích lũy ({profile.wins}W / {profile.losses}L / {profile.draws}D)
              </div>
            </div>
            <div className="stat-tile">
              <div className="stat-value" style={{ color: 'var(--cat-challenge)' }}>
                {profile.challengesCorrect}/{profile.challengesTotal}
              </div>
              <div className="stat-label">Câu Thử Thách THCS đúng</div>
            </div>
          </div>

          <div className="lab-panel" style={{ padding: 14 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 6, fontSize: 13, fontWeight: 700 }}>
              <span>🧪 Tiến độ khám phá Hợp chất</span>
              <span style={{ color: 'var(--cat-compound)' }}>
                {profile.unlockedCompoundCount} / {profile.totalCompoundCount || 188} ({unlockPct}%)
              </span>
            </div>
            <div className="progress-track">
              <div className="progress-fill" style={{ width: `${unlockPct}%` }} />
            </div>
          </div>
        </div>
      </div>

      {/* CÀI ĐẶT ÂM THANH (MASTER + BGM + SFX) */}
      <div className="lab-panel" style={{ marginTop: 18 }}>
        <div className="lab-panel-header">
          <h2 className="section-title">🔊 CÀI ĐẶT ÂM THANH (MASTER · BGM · SFX)</h2>
          {audioMsg && <span style={{ fontSize: 12, color: 'var(--cat-spell)', fontWeight: 700 }}>{audioMsg}</span>}
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 700 }}>
              <input
                type="checkbox"
                checked={!audioSettings.masterMuted}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, masterMuted: !e.target.checked })}
              />
              Âm lượng tổng (Master · Phím tắt M trong trận)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={audioSettings.masterVolume}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, masterVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 42 }}>
                {audioSettings.masterMuted ? 'MUTE' : `${Math.round(audioSettings.masterVolume * 100)}%`}
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 600 }}>
              <input
                type="checkbox"
                checked={audioSettings.bgmEnabled}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, bgmEnabled: e.target.checked })}
              />
              Nhạc nền phòng thí nghiệm (BGM)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={audioSettings.bgmVolume}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, bgmVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 42 }}>
                {Math.round(audioSettings.bgmVolume * 100)}%
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 14, flexWrap: 'wrap' }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13.5, fontWeight: 600 }}>
              <input
                type="checkbox"
                checked={audioSettings.sfxEnabled}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, sfxEnabled: e.target.checked })}
              />
              Hiệu ứng âm thanh ra bài / tổng hợp / mở khóa / giao chiến (SFX)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={audioSettings.sfxVolume}
                onChange={(e) => void handleUpdateAudio({ ...audioSettings, sfxVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 42 }}>
                {Math.round(audioSettings.sfxVolume * 100)}%
              </span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
