import type {
  ActionLogEntryDto,
  ActiveMatchResumeDto,
  AudioSettingsDto,
  AuthResponseDto,
  CardDefinitionDto,
  CommandRequestDto,
  CompoundCollectionDto,
  CustomDeckDto,
  DeckValidationResultDto,
  KnowledgeTopicDto,
  LeaderboardEntryDto,
  MatchHistoryEntryDto,
  MatchSnapshotDto,
  MatchmakingStatusDto,
  PlayerProfileDto,
  PlayerRole,
  RoomSnapshotDto,
  SaveCustomDeckRequest,
  SavedMatchSummaryDto,
  StandardDeckDto,
  SynthesisCheckResponseDto,
} from '../types/api';

const TOKEN_KEY = 'hhct_nhom2_token';
const PROFILE_KEY = 'hhct_nhom2_profile';

export class ApiError extends Error {
  errorCode: string;
  status: number;
  constructor(status: number, errorCode: string, message: string) {
    super(message);
    this.status = status;
    this.errorCode = errorCode;
  }
}

export function resolveAvatarSrc(avatarKey?: string | null, fallback = 'avatar-player'): string {
  if (!avatarKey) return `/assets/arena/${fallback}.png`;
  if (avatarKey.startsWith('data:') || avatarKey.startsWith('/') || avatarKey.startsWith('http')) {
    return avatarKey;
  }
  return `/assets/arena/${avatarKey}.png`;
}

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function getStoredProfile(): PlayerProfileDto | null {
  const raw = localStorage.getItem(PROFILE_KEY);
  if (!raw) return null;
  try {
    return JSON.parse(raw) as PlayerProfileDto;
  } catch {
    return null;
  }
}

export function saveAuthSession(auth: AuthResponseDto): void {
  localStorage.setItem(TOKEN_KEY, auth.token);
  localStorage.setItem(PROFILE_KEY, JSON.stringify(auth.profile));
}

export function saveStoredProfile(profile: PlayerProfileDto): void {
  localStorage.setItem(PROFILE_KEY, JSON.stringify(profile));
}

export function clearAuthSession(): void {
  localStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(PROFILE_KEY);
}

async function request<T>(url: string, init: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init.headers as Record<string, string> | undefined),
  };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(url, { ...init, headers });
  if (res.status === 204) {
    return undefined as T;
  }

  const text = await res.text();
  let data: unknown = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = null;
  }

  if (!res.ok) {
    const errObj = data as { errorCode?: string; message?: string } | null;
    if (res.status === 401) {
      clearAuthSession();
    }
    throw new ApiError(
      res.status,
      errObj?.errorCode || 'HTTP_ERROR',
      errObj?.message || `Yêu cầu thất bại (HTTP ${res.status}).`
    );
  }

  return data as T;
}

export const api = {
  register: (
    username: string,
    password: string,
    displayName: string,
    avatarKey = 'avatar-player',
    extra?: { role?: PlayerRole; schoolName?: string; className?: string; birthYear?: number | null }
  ) =>
    request<AuthResponseDto>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ username, password, displayName, avatarKey, ...extra }),
    }),

  login: (username: string, password: string) =>
    request<AuthResponseDto>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),

  getProfile: () => request<PlayerProfileDto>('/api/profile/me'),

  updateProfile: (payload: {
    displayName: string;
    avatarKey?: string;
    role?: PlayerRole;
    schoolName?: string | null;
    className?: string | null;
    birthYear?: number | null;
  }) =>
    request<PlayerProfileDto>('/api/profile/me', {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  updateAudio: (settings: AudioSettingsDto) =>
    request<PlayerProfileDto>('/api/profile/audio', {
      method: 'PUT',
      body: JSON.stringify(settings),
    }),

  getLeaderboard: (params?: { limit?: number; search?: string; tierGroup?: string }) => {
    const qs = new URLSearchParams();
    qs.set('limit', String(params?.limit ?? 50));
    if (params?.search) qs.set('search', params.search);
    if (params?.tierGroup && params.tierGroup !== 'ALL') qs.set('tierGroup', params.tierGroup);
    return request<LeaderboardEntryDto[]>(`/api/leaderboard?${qs.toString()}`);
  },

  getCards: (params?: { category?: string; standardOnly?: boolean; search?: string }) => {
    const qs = new URLSearchParams();
    if (params?.category) qs.set('category', params.category);
    if (params?.standardOnly) qs.set('standardOnly', 'true');
    if (params?.search) qs.set('search', params.search);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<CardDefinitionDto[]>(`/api/catalog/cards${suffix}`);
  },

  getStandardDeck: () => request<StandardDeckDto>('/api/catalog/standard-deck'),
  getKnowledge: () => request<KnowledgeTopicDto[]>('/api/catalog/knowledge'),

  // Bộ bài tiêu chuẩn & tùy chỉnh 40 lá (32 Nguyên tố + 5 Phép + 3 Bẫy)
  getMyDecks: () => request<CustomDeckDto[]>('/api/decks/mine'),
  validateDeck: (req: SaveCustomDeckRequest) =>
    request<DeckValidationResultDto>('/api/decks/validate', {
      method: 'POST',
      body: JSON.stringify(req),
    }),
  createDeck: (req: SaveCustomDeckRequest) =>
    request<CustomDeckDto>('/api/decks', {
      method: 'POST',
      body: JSON.stringify(req),
    }),
  updateDeck: (deckId: string, req: SaveCustomDeckRequest) =>
    request<CustomDeckDto>(`/api/decks/${encodeURIComponent(deckId)}`, {
      method: 'PUT',
      body: JSON.stringify(req),
    }),
  deleteDeck: (deckId: string) =>
    request<void>(`/api/decks/${encodeURIComponent(deckId)}`, { method: 'DELETE' }),
  selectDeck: (deckId: string) =>
    request<{ activeDeckId: string }>(`/api/decks/${encodeURIComponent(deckId)}/select`, { method: 'POST' }),

  // Bộ sưu tập mở khóa Hợp chất
  getCompoundCollection: () => request<CompoundCollectionDto>('/api/collection/compounds'),

  // Phòng riêng & Đấu nhanh Online
  createRoom: (opts?: { matchTimeLimitSeconds?: number; turnTimeLimitSeconds?: number; deckId?: string }) =>
    request<RoomSnapshotDto>('/api/rooms', {
      method: 'POST',
      body: JSON.stringify(opts ?? {}),
    }),
  joinRoom: (code: string, deckId?: string) =>
    request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/join`, {
      method: 'POST',
      body: JSON.stringify({ deckId }),
    }),
  getRoom: (code: string) => request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}`),
  updateRoomConfig: (code: string, matchTimeLimitSeconds: number, turnTimeLimitSeconds: number) =>
    request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/config`, {
      method: 'PUT',
      body: JSON.stringify({ matchTimeLimitSeconds, turnTimeLimitSeconds }),
    }),
  selectRoomDeck: (code: string, deckId: string) =>
    request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/deck`, {
      method: 'PUT',
      body: JSON.stringify({ deckId }),
    }),
  setRoomReady: (code: string, isReady: boolean) =>
    request<RoomSnapshotDto>(`/api/rooms/${encodeURIComponent(code)}/ready`, {
      method: 'POST',
      body: JSON.stringify({ isReady }),
    }),
  leaveRoom: (code: string) => request<RoomSnapshotDto | null>(`/api/rooms/${encodeURIComponent(code)}/leave`, { method: 'POST' }),

  joinQueue: (opts?: { deckId?: string; matchTimeLimitSeconds?: number; turnTimeLimitSeconds?: number }) =>
    request<MatchmakingStatusDto>('/api/matchmaking/join', {
      method: 'POST',
      body: JSON.stringify(opts ?? {}),
    }),
  cancelQueue: () => request<MatchmakingStatusDto>('/api/matchmaking/cancel', { method: 'POST' }),
  getQueueStatus: () => request<MatchmakingStatusDto>('/api/matchmaking/status'),

  // Trận đấu, kết nối lại & kiểm tra tổng hợp
  getActiveMatch: () => request<ActiveMatchResumeDto | null>('/api/matches/active'),

  startPracticeAi: (
    difficulty: 'Easy' | 'Hard',
    opts?: { deckId?: string; matchTimeLimitSeconds?: number; turnTimeLimitSeconds?: number }
  ) =>
    request<MatchSnapshotDto>('/api/matches/practice', {
      method: 'POST',
      body: JSON.stringify({
        difficulty,
        deckId: opts?.deckId,
        matchTimeLimitSeconds: opts?.matchTimeLimitSeconds ?? 0,
        turnTimeLimitSeconds: opts?.turnTimeLimitSeconds ?? 60,
      }),
    }),

  getMatchSnapshot: (matchId: string) => request<MatchSnapshotDto>(`/api/matches/${matchId}`),

  checkSynthesisMaterials: (matchId: string, materialInstanceIds: string[], balanceCardInstanceId?: string | null) =>
    request<SynthesisCheckResponseDto>(`/api/matches/${matchId}/synthesis/check`, {
      method: 'POST',
      body: JSON.stringify({
        materialInstanceIds,
        balanceCardInstanceId: balanceCardInstanceId || null,
      }),
    }),

  submitCommand: (matchId: string, command: CommandRequestDto) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/commands`, {
      method: 'POST',
      body: JSON.stringify({ ...command, actionId: command.actionId || crypto.randomUUID() }),
    }),

  setPause: (matchId: string, paused: boolean) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/pause`, {
      method: 'POST',
      body: JSON.stringify({ paused }),
    }),

  rematch: (matchId: string) =>
    request<MatchSnapshotDto>(`/api/matches/${matchId}/rematch`, { method: 'POST' }),

  saveMatch: (matchId: string, saveName?: string) =>
    request<SavedMatchSummaryDto>(`/api/matches/${matchId}/save`, {
      method: 'POST',
      body: JSON.stringify({ saveName }),
    }),

  listSaves: () => request<SavedMatchSummaryDto[]>('/api/saves'),
  loadSave: (saveId: string) => request<MatchSnapshotDto>(`/api/saves/${saveId}/load`, { method: 'POST' }),
  deleteSave: (saveId: string) => request<void>(`/api/saves/${saveId}`, { method: 'DELETE' }),

  getHistory: () => request<MatchHistoryEntryDto[]>('/api/history'),
  getHistoryDetail: (matchId: string) =>
    request<{ entry: MatchHistoryEntryDto; logs: ActionLogEntryDto[] }>(`/api/history/${matchId}`),
};
