import { useState } from 'react';
import type { AudioSettingsDto } from '../types/api';
import { api, saveStoredProfile } from '../services/apiClient';
import { audioService } from '../services/audioService';

export function SettingsPauseModal({
  open,
  inMatch = false,
  canPauseClock = false,
  isPaused = false,
  onTogglePause,
  onSaveMatch,
  onSurrender,
  onClose,
}: {
  open: boolean;
  inMatch?: boolean;
  canPauseClock?: boolean;
  isPaused?: boolean;
  onTogglePause?: (paused: boolean) => Promise<void>;
  onSaveMatch?: (saveName: string) => Promise<void>;
  onSurrender?: () => Promise<void>;
  onClose: () => void;
}) {
  const [settings, setSettings] = useState<AudioSettingsDto>(() => audioService.getSettings());
  const [saveName, setSaveName] = useState('');
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (!open) return null;

  const updateAudio = async (next: AudioSettingsDto) => {
    setSettings(next);
    audioService.applySettings(next);
    if (!next.masterMuted && next.sfxEnabled) {
      audioService.playSfx('click');
    }
    try {
      const updated = await api.updateAudio(next);
      saveStoredProfile(updated);
    } catch {
      // Đã lưu bền vững trong localStorage
    }
  };

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal-box" style={{ maxWidth: 640 }} onClick={(e) => e.stopPropagation()}>
        <div className="modal-header">
          <h3 className="section-title">
            {inMatch ? '⚙ TẠM DỪNG & CÀI ĐẶT TRẬN ĐẤU' : '🔊 CÀI ĐẶT ÂM THANH & TÓM TẮT LUẬT'}
          </h3>
          <button className="btn btn-ghost btn-sm" onClick={onClose}>
            ✕ Đóng (Esc)
          </button>
        </div>

        {statusMsg && <div className="info-banner">{statusMsg}</div>}

        {inMatch && (
          <div className="lab-panel" style={{ marginBottom: 14, padding: 14 }}>
            <div className="form-label" style={{ marginBottom: 8 }}>
              Điều khiển Trận đấu
            </div>
            {canPauseClock ? (
              <p className="muted-text" style={{ marginBottom: 10 }}>
                Chế độ Luyện tập AI hỗ trợ tạm dừng đồng hồ trận &amp; đồng hồ lượt.
              </p>
            ) : (
              <p className="muted-text" style={{ marginBottom: 10 }}>
                Trận Online 1v1: mở bảng cài đặt <strong>không dừng đồng hồ server</strong> để đảm bảo công bằng.
              </p>
            )}

            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', marginBottom: 12 }}>
              {canPauseClock && onTogglePause && (
                <button
                  className="btn btn-gold btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onTogglePause(!isPaused);
                      setStatusMsg(!isPaused ? 'Đã tạm dừng đồng hồ trận AI.' : 'Đã tiếp tục trận đấu.');
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  {isPaused ? '▶ Tiếp tục trận' : '⏸ Tạm dừng đồng hồ'}
                </button>
              )}

              {onSurrender && (
                <button
                  className="btn btn-danger btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onSurrender();
                      onClose();
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  🏳 Đầu hàng trận này
                </button>
              )}
            </div>

            {onSaveMatch && (
              <div style={{ display: 'flex', gap: 8 }}>
                <input
                  className="form-input"
                  style={{ flex: 1 }}
                  placeholder="Tên bản lưu (vd: Trước combo Fe₂O₃)..."
                  value={saveName}
                  onChange={(e) => setSaveName(e.target.value)}
                />
                <button
                  className="btn btn-success btn-sm"
                  disabled={busy}
                  onClick={async () => {
                    setBusy(true);
                    try {
                      await onSaveMatch(saveName.trim() || `Bản lưu ${new Date().toLocaleTimeString('vi-VN')}`);
                      setStatusMsg('Đã lưu 100% trạng thái ván đấu!');
                      setSaveName('');
                    } finally {
                      setBusy(false);
                    }
                  }}
                >
                  💾 Lưu
                </button>
              </div>
            )}
          </div>
        )}

        <div className="lab-panel" style={{ marginBottom: 14, padding: 14 }}>
          <div className="form-label" style={{ marginBottom: 10 }}>
            Âm thanh Tổng · BGM · SFX (Phím nhanh <kbd>M</kbd> để tắt/bật toàn bộ)
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 10, gap: 10 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13, fontWeight: 700 }}>
              <input
                type="checkbox"
                checked={!settings.masterMuted}
                onChange={(e) => void updateAudio({ ...settings, masterMuted: !e.target.checked })}
              />
              Âm lượng tổng (Master)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={settings.masterVolume}
                onChange={(e) => void updateAudio({ ...settings, masterVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 36 }}>
                {settings.masterMuted ? 'MUTE' : `${Math.round(settings.masterVolume * 100)}%`}
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 10, gap: 10 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
              <input
                type="checkbox"
                checked={settings.bgmEnabled}
                onChange={(e) => void updateAudio({ ...settings, bgmEnabled: e.target.checked })}
              />
              Nhạc nền phòng thí nghiệm (BGM)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={settings.bgmVolume}
                onChange={(e) => void updateAudio({ ...settings, bgmVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 36 }}>
                {Math.round(settings.bgmVolume * 100)}%
              </span>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 12, gap: 10 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: 13 }}>
              <input
                type="checkbox"
                checked={settings.sfxEnabled}
                onChange={(e) => void updateAudio({ ...settings, sfxEnabled: e.target.checked })}
              />
              Hiệu ứng âm thanh (SFX)
            </label>
            <div style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
              <input
                type="range"
                min={0}
                max={1}
                step={0.05}
                value={settings.sfxVolume}
                onChange={(e) => void updateAudio({ ...settings, sfxVolume: Number(e.target.value) })}
              />
              <span style={{ fontFamily: 'var(--font-mono)', fontSize: 12, minWidth: 36 }}>
                {Math.round(settings.sfxVolume * 100)}%
              </span>
            </div>
          </div>

          <div style={{ borderTop: '1px solid rgba(92,212,255,0.2)', paddingTop: 10 }}>
            <div style={{ fontSize: 11, fontWeight: 800, color: 'var(--card-meta-muted)', marginBottom: 6 }}>
              NGHE THỬ NHẠC NỀN ĐỘNG (BGM ANIME DUEL)
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginBottom: 10 }}>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  audioService.setBgmScene('menu');
                  audioService.startBgmOnInteraction();
                }}
              >
                🎵 Sảnh Lab (116 BPM)
              </button>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  audioService.setBgmScene('battle');
                  audioService.startBgmOnInteraction();
                }}
              >
                ⚔️ Đấu Trí (126 BPM)
              </button>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  audioService.setBgmScene('climax');
                  audioService.startBgmOnInteraction();
                }}
              >
                🔥 Kịch tính LP thấp (138 BPM)
              </button>
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  audioService.setBgmScene('challenge');
                  audioService.startBgmOnInteraction();
                }}
              >
                ❓ Thử Thách 20s
              </button>
            </div>
            <div style={{ fontSize: 11, fontWeight: 800, color: 'var(--card-meta-muted)', marginBottom: 8 }}>
              NGHE THỬ HIỆU ỨNG ÂM THANH (SFX)
            </div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playAttackClash(700, 0, true)}>
                🔥 Giao chiến
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('cardPlace')}>
                🃏 Ra bài
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playCardRefill(2)}>
                🎴 Rút bù bài
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('trapTrigger')}>
                ⚡ Bẫy kích hoạt
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('synthesize')}>
                ⚗️ Tổng hợp
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('unlockCompound')}>
                ✨ Mở khóa chất
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('acidSizzle')}>
                🧪 Phản ứng Axit
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playLpDrain(800)}>
                📉 Trừ LP
              </button>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => audioService.playSfx('lpHeal')}>
                💚 Hồi LP
              </button>
            </div>
          </div>
        </div>

        <div className="lab-panel" style={{ padding: 14, fontSize: 12.5, lineHeight: 1.6 }}>
          <div className="form-label" style={{ marginBottom: 6, color: 'var(--hud-rank-gold)' }}>
            Tóm tắt Luật chuẩn (224 thẻ · 100 câu hỏi THCS)
          </div>
          • <strong>Bộ bài thi đấu 40 lá chuẩn:</strong> đúng <strong>32 Nguyên tố + 5 Bài Phép (gồm CB-∞) + 3 Bài Bẫy</strong> (0 Hợp chất trong bộ bài chính).
          <br />• <strong>Bàn đấu đối xứng, +1 lá cuối lượt &amp; Mức trần 6 lá:</strong> <strong>5 ô Nguyên tố/Hợp chất + 2 ô Phép/Bẫy</strong>; rút bù tức thì về đủ <strong>5 lá</strong> trong lượt và <strong>phát thêm +1 lá sau mỗi lượt đánh</strong>. Mức trần tối đa <strong>6 lá (Max = 6)</strong> — nếu vượt <strong>6 lá</strong>, hệ thống kích hoạt ngay <strong>pha Bỏ bài thừa</strong> (chọn bỏ vào Mộ hoặc xác nhận lá cũ nhất được đề xuất đến khi còn 6 lá).
          <br />• <strong>Tổng hợp chọn nguyên liệu trước:</strong> ghép thành công lần đầu sẽ <strong>mở khóa vĩnh viễn</strong> hợp chất trong Bộ sưu tập (188 chất).
        </div>
      </div>
    </div>
  );
}
