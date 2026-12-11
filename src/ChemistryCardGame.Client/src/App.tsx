import { useEffect, useState } from 'react';
import { BrowserRouter, Navigate, Route, Routes, useLocation } from 'react-router-dom';
import type { PlayerProfileDto } from './types/api';
import { api, clearAuthSession, getStoredProfile, getStoredToken, saveStoredProfile } from './services/apiClient';
import { audioService } from './services/audioService';
import { signalRClient } from './services/signalRClient';
import { TopNavBar } from './components/TopNavBar';
import { SettingsPauseModal } from './components/SettingsPauseModal';
import { AuthPage } from './pages/AuthPage';
import { MainMenuPage } from './pages/MainMenuPage';
import { ProfilePage } from './pages/ProfilePage';
import { MatchmakingPage } from './pages/MatchmakingPage';
import { PrivateRoomPage } from './pages/PrivateRoomPage';
import { RoomLobbyPage } from './pages/RoomLobbyPage';
import { PracticePage } from './pages/PracticePage';
import { DeckCatalogPage } from './pages/DeckCatalogPage';
import { HowToPlayPage } from './pages/HowToPlayPage';
import { HistoryLeaderboardPage } from './pages/HistoryLeaderboardPage';
import { MatchArenaPage } from './pages/MatchArenaPage';

export const BASE_PATH = '/dau-tri-the-bai-hoa-hoc';

function AuthenticatedShell({
  profile,
  onProfileUpdated,
  onLogout,
}: {
  profile: PlayerProfileDto;
  onProfileUpdated: (p: PlayerProfileDto) => void;
  onLogout: () => void;
}) {
  const { pathname } = useLocation();
  const [showSettings, setShowSettings] = useState(false);
  const isArena = pathname.includes('/tran-dau/') || pathname.startsWith('/match/');

  useEffect(() => {
    if (!isArena) {
      audioService.setBgmScene('menu');
    }
  }, [isArena]);

  return (
    <>
      {!isArena && (
        <TopNavBar profile={profile} onOpenSettings={() => setShowSettings(true)} onLogout={onLogout} />
      )}
      <Routes>
        <Route path={BASE_PATH} element={<MainMenuPage profile={profile} />} />
        <Route path={`${BASE_PATH}/ho-so`} element={<ProfilePage profile={profile} onProfileUpdated={onProfileUpdated} />} />
        <Route path={`${BASE_PATH}/dau-nhanh`} element={<MatchmakingPage profile={profile} />} />
        <Route path={`${BASE_PATH}/phong-rieng`} element={<PrivateRoomPage />} />
        <Route path={`${BASE_PATH}/phong-rieng/:code`} element={<RoomLobbyPage profile={profile} />} />
        <Route path={`${BASE_PATH}/luyen-ai`} element={<PracticePage />} />
        <Route path={`${BASE_PATH}/bo-bai`} element={<DeckCatalogPage />} />
        <Route path={`${BASE_PATH}/huong-dan`} element={<HowToPlayPage />} />
        <Route path={`${BASE_PATH}/xep-hang`} element={<HistoryLeaderboardPage profile={profile} />} />
        <Route path={`${BASE_PATH}/tran-dau/:matchId`} element={<MatchArenaPage />} />

        {/* Chuyển hướng tương thích ngược từ đường dẫn cũ */}
        <Route path="/quick-match" element={<Navigate to={`${BASE_PATH}/dau-nhanh`} replace />} />
        <Route path="/rooms" element={<Navigate to={`${BASE_PATH}/phong-rieng`} replace />} />
        <Route path="/rooms/:code" element={<RoomLobbyPage profile={profile} />} />
        <Route path="/practice" element={<Navigate to={`${BASE_PATH}/luyen-ai`} replace />} />
        <Route path="/decks" element={<Navigate to={`${BASE_PATH}/bo-bai`} replace />} />
        <Route path="/leaderboard" element={<Navigate to={`${BASE_PATH}/xep-hang`} replace />} />
        <Route path="/profile" element={<Navigate to={`${BASE_PATH}/ho-so`} replace />} />
        <Route path="/match/:matchId" element={<MatchArenaPage />} />
        <Route path="*" element={<Navigate to={BASE_PATH} replace />} />
      </Routes>
      <SettingsPauseModal open={showSettings} onClose={() => setShowSettings(false)} />
    </>
  );
}

function UnauthenticatedShell({ onAuthenticated }: { onAuthenticated: (p: PlayerProfileDto) => void }) {
  const { pathname } = useLocation();
  if (pathname === '/') {
    return <Navigate to={BASE_PATH} replace />;
  }
  if (pathname === '/quick-match') {
    return <Navigate to={`${BASE_PATH}/dau-nhanh`} replace />;
  }
  return <AuthPage onAuthenticated={onAuthenticated} />;
}

export default function App() {
  const [profile, setProfile] = useState<PlayerProfileDto | null>(() =>
    getStoredToken() ? getStoredProfile() : null
  );
  const [checking, setChecking] = useState<boolean>(() => Boolean(getStoredToken()));

  useEffect(() => {
    const unlockAudio = () => {
      audioService.startBgmOnInteraction();
    };
    window.addEventListener('pointerdown', unlockAudio, { once: true });
    window.addEventListener('keydown', unlockAudio, { once: true });
    return () => {
      window.removeEventListener('pointerdown', unlockAudio);
      window.removeEventListener('keydown', unlockAudio);
    };
  }, []);

  useEffect(() => {
    if (!getStoredToken()) {
      setChecking(false);
      return;
    }
    void api
      .getProfile()
      .then((p) => {
        saveStoredProfile(p);
        setProfile(p);
        audioService.applySettings(p.audioSettings);
      })
      .catch(() => {
        clearAuthSession();
        setProfile(null);
      })
      .finally(() => setChecking(false));
  }, []);

  const handleLogout = () => {
    void signalRClient.disconnect();
    clearAuthSession();
    setProfile(null);
  };

  if (checking) {
    return (
      <div style={{ minHeight: '100vh', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
        ⚛ Đang khôi phục phiên phòng thí nghiệm...
      </div>
    );
  }

  return (
    <BrowserRouter>
      {profile ? (
        <AuthenticatedShell profile={profile} onProfileUpdated={setProfile} onLogout={handleLogout} />
      ) : (
        <UnauthenticatedShell onAuthenticated={setProfile} />
      )}
    </BrowserRouter>
  );
}
