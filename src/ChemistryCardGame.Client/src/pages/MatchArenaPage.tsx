import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { api, ApiError, resolveAvatarSrc } from '../services/apiClient';
import { audioService } from '../services/audioService';
import { signalRClient } from '../services/signalRClient';
import type {
  BattlePosition,
  CardDefinitionDto,
  CardInstanceViewDto,
  ChallengeOutcomeDto,
  CombatClashDto,
  CommandRequestDto,
  EffectVisualDto,
  MatchSnapshotDto,
} from '../types/api';
import { CardArtBox, FieldMonsterCard, HandMiniCard } from '../components/ChemCard';
import { SynthesisModal } from '../components/SynthesisModal';
import { ChallengeQuestionModal } from '../components/ChallengeQuestionModal';
import { CardDetailModal } from '../components/CardDetailModal';
import { SettingsPauseModal } from '../components/SettingsPauseModal';
import { CombatClashOverlay } from '../components/CombatClashOverlay';
import { ShortcutHelpModal } from '../components/ShortcutHelpModal';
import { InMatchGuideModal } from '../components/InMatchGuideModal';

interface ArenaToast {
  id: number;
  dedupeKey?: string;
  kind: 'info' | 'effect' | 'unlock' | 'error';
  text: string;
}

interface SynthesisBannerData {
  id: string;
  cardCode: string;
  cardName: string;
  formula: string;
  artworkPath: string;
  statText: string;
  headlineVi: string;
  summaryVi: string;
}

const NOTIF_DURATION_MS = 5000;

function formatClock(totalSeconds: number): string {
  const s = Math.max(0, Math.floor(totalSeconds));
  const mm = String(Math.floor(s / 60)).padStart(2, '0');
  const ss = String(s % 60).padStart(2, '0');
  return `${mm}:${ss}`;
}

function formatModeBadge(mode: string): string {
  switch (mode) {
    case 'QuickMatch':
      return 'ĐẤU NHANH 1V1 ONLINE';
    case 'PrivateRoom':
      return 'PHÒNG RIÊNG 1V1 ONLINE';
    case 'PracticeAiHard':
      return 'THỬ THÁCH AI (TẮT GỢI Ý)';
    default:
      return 'AI CƠ BẢN (CÓ GỢI Ý)';
  }
}

function formatPhaseVi(phase: string, handLimit = 6): string {
  switch (phase) {
    case 'Draw':
      return 'RÚT BÀI';
    case 'Action':
      return 'HÀNH ĐỘNG';
    case 'ChallengePending':
      return 'THỬ THÁCH';
    case 'DiscardPending':
      return `BỎ BÀI THỪA (>${handLimit} LÁ)`;
    case 'Battle':
      return 'CHIẾN ĐẤU';
    case 'End':
      return 'KẾT LƯỢT';
    case 'Finished':
      return 'KẾT THÚC';
    default:
      return phase.toUpperCase();
  }
}

function loadSeenNotificationKeys(matchId: string): Set<string> {
  try {
    const raw = sessionStorage.getItem(`hhct_seen_notifs_${matchId}`);
    if (!raw) return new Set<string>();
    const parsed = JSON.parse(raw);
    return Array.isArray(parsed) ? new Set<string>(parsed.map(String)) : new Set<string>();
  } catch {
    return new Set<string>();
  }
}

function persistSeenNotificationKeys(matchId: string, keys: Set<string>): void {
  try {
    sessionStorage.setItem(`hhct_seen_notifs_${matchId}`, JSON.stringify(Array.from(keys).slice(-300)));
  } catch {
    // ignore storage quota errors
  }
}

export function MatchArenaPage() {
  const { matchId = '' } = useParams();
  const navigate = useNavigate();

  const [snapshot, setSnapshot] = useState<MatchSnapshotDto | null>(null);
  const [catalogMap, setCatalogMap] = useState<Map<string, CardDefinitionDto>>(new Map());
  const [selectedHandId, setSelectedHandId] = useState<string | null>(null);
  const [selectedFieldId, setSelectedFieldId] = useState<string | null>(null);
  const [discardPickId, setDiscardPickId] = useState<string | null>(null);
  const [playPosition, setPlayPosition] = useState<BattlePosition>('Attack');
  const [targetingMode, setTargetingMode] = useState<
    'none' | 'attack' | 'acidSpell' | 'electrolysis' | 'allyBoost' | 'litmus'
  >('none');

  const [showSynthesis, setShowSynthesis] = useState(false);
  const [showSettings, setShowSettings] = useState(false);
  const [showGuideModal, setShowGuideModal] = useState(false);
  const [showShortcutsModal, setShowShortcutsModal] = useState(false);
  const [showLogDrawer, setShowLogDrawer] = useState(false);
  const [graveModalOwner, setGraveModalOwner] = useState<'viewer' | 'opponent' | null>(null);
  const [inspectCard, setInspectCard] = useState<CardDefinitionDto | null>(null);
  const [dismissedOutcomeKey, setDismissedOutcomeKey] = useState<string | null>(null);

  // Thông báo tạm (tự ẩn sau 5s hoặc biến mất ngay khi người chơi thao tác)
  const [activeClash, setActiveClash] = useState<CombatClashDto | null>(null);
  const [synthesisBanner, setSynthesisBanner] = useState<SynthesisBannerData | null>(null);
  const [activeEffectFx, setActiveEffectFx] = useState<EffectVisualDto | null>(null);
  const [toasts, setToasts] = useState<ArenaToast[]>([]);
  const [error, setError] = useState<string | null>(null);

  // Thông báo cuối trận 5 giây (hiện điểm đối thủ & điểm của bạn) trước khi mở bảng kết thúc trận
  const [finalCountdownSec, setFinalCountdownSec] = useState<number | null>(null);
  const [showResultModal, setShowResultModal] = useState<boolean>(false);

  const [busy, setBusy] = useState(false);
  const [matchSec, setMatchSec] = useState(0);
  const [turnSec, setTurnSec] = useState(60);
  const [aiDelaySec, setAiDelaySec] = useState(0);

  const [displayMyLp, setDisplayMyLp] = useState<number>(4000);
  const [displayOppLp, setDisplayOppLp] = useState<number>(4000);
  const [myLpFx, setMyLpFx] = useState<{ delta: number; key: number } | null>(null);
  const [oppLpFx, setOppLpFx] = useState<{ delta: number; key: number } | null>(null);

  const prevSnapRef = useRef<MatchSnapshotDto | null>(null);
  const lastClashEventIdRef = useRef<number>(0);
  const lastEffectEventIdRef = useRef<number>(0);
  const lastChallengeIdRef = useRef<string | null>(null);
  const toastCounterRef = useRef<number>(0);
  const toastTimersRef = useRef<Map<number, number>>(new Map());
  const synthTimerRef = useRef<number | null>(null);
  const seenNotifKeysRef = useRef<Set<string>>(new Set());

  const markNotifSeen = useCallback(
    (key: string): boolean => {
      if (seenNotifKeysRef.current.has(key)) return false;
      seenNotifKeysRef.current.add(key);
      if (matchId) persistSeenNotificationKeys(matchId, seenNotifKeysRef.current);
      return true;
    },
    [matchId]
  );

  // Đóng toàn bộ thông báo tạm ngay lập tức khi người chơi thao tác
  const dismissTransientNotifications = useCallback(() => {
    for (const timer of toastTimersRef.current.values()) {
      window.clearTimeout(timer);
    }
    toastTimersRef.current.clear();
    if (synthTimerRef.current !== null) {
      window.clearTimeout(synthTimerRef.current);
      synthTimerRef.current = null;
    }
    setToasts([]);
    setActiveClash(null);
    setSynthesisBanner(null);
    setError(null);
  }, []);

  const dismissSingleToast = useCallback((id: number) => {
    const timer = toastTimersRef.current.get(id);
    if (timer !== undefined) {
      window.clearTimeout(timer);
      toastTimersRef.current.delete(id);
    }
    setToasts((prev) => prev.filter((t) => t.id !== id));
  }, []);

  // Thông báo tạm tức thời (cho lỗi thao tác / đổi cài đặt) — tự ẩn sau 5s hoặc khi thao tác tiếp
  const pushTransientToast = useCallback((text: string, kind: ArenaToast['kind'] = 'info') => {
    const id = ++toastCounterRef.current;
    setToasts((prev) => [...prev.slice(-3), { id, kind, text }]);
    const timer = window.setTimeout(() => {
      toastTimersRef.current.delete(id);
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, NOTIF_DURATION_MS);
    toastTimersRef.current.set(id, timer);
  }, []);

  // Thông báo nhỏ bên phải màn hình CHỈ HIỂN THỊ ĐÚNG 1 LẦN theo dedupeKey (không bao giờ lặp lại sau khi đọc)
  const pushToastOnce = useCallback(
    (dedupeKey: string, text: string, kind: ArenaToast['kind'] = 'info') => {
      if (!markNotifSeen(dedupeKey)) return;
      const id = ++toastCounterRef.current;
      setToasts((prev) => [...prev.slice(-3), { id, dedupeKey, kind, text }]);
      const timer = window.setTimeout(() => {
        toastTimersRef.current.delete(id);
        setToasts((prev) => prev.filter((t) => t.id !== id));
      }, NOTIF_DURATION_MS);
      toastTimersRef.current.set(id, timer);
    },
    [markNotifSeen]
  );

  // Banner thông báo tổng hợp chất (chỉ hiện 1 lần cho mỗi sự kiện, tự tắt sau 5s hoặc khi người chơi thao tác)
  const showSynthesisBannerOnce = useCallback(
    (dedupeKey: string, banner: SynthesisBannerData) => {
      if (!markNotifSeen(dedupeKey)) return;
      if (synthTimerRef.current !== null) {
        window.clearTimeout(synthTimerRef.current);
      }
      setSynthesisBanner(banner);
      synthTimerRef.current = window.setTimeout(() => {
        synthTimerRef.current = null;
        setSynthesisBanner((cur) => (cur?.id === banner.id ? null : cur));
      }, NOTIF_DURATION_MS);
    },
    [markNotifSeen]
  );

  const animateLpRoll = useCallback((from: number, to: number, setter: (val: number) => void) => {
    if (from === to) {
      setter(to);
      return;
    }
    const duration = Math.min(680, Math.max(280, Math.abs(to - from) * 0.42));
    const start = performance.now();
    const tick = (now: number) => {
      const t = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - t, 3);
      setter(Math.round(from + (to - from) * eased));
      if (t < 1) requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }, []);

  const applySnapshot = useCallback(
    (next: MatchSnapshotDto) => {
      const prev = prevSnapRef.current;
      if (prev && prev.matchId === next.matchId && prev.version > next.version) {
        return;
      }

      if (!prev || prev.matchId !== next.matchId) {
        setDisplayMyLp(next.viewer.lifePoints);
        setDisplayOppLp(next.opponent.lifePoints);
        lastClashEventIdRef.current = next.lastCombatClash?.eventId ?? 0;
        lastEffectEventIdRef.current = next.lastEffectVisual?.eventId ?? 0;
        lastChallengeIdRef.current = next.activeChallenge?.challengeInstanceId ?? null;

        // Đánh dấu toàn bộ sự kiện cũ đã tồn tại trước khi tải trang/reconnect là đã đọc -> không hiển thị lại
        if (next.lastCombatClash) markNotifSeen(`clash:${next.lastCombatClash.eventId}`);
        if (next.lastEffectVisual) {
          markNotifSeen(`effect:${next.lastEffectVisual.eventId}`);
          markNotifSeen(`synth-fx:${next.lastEffectVisual.eventId}`);
        }
        for (const l of next.recentLogs) {
          markNotifSeen(`log:${l.sequenceNumber}`);
          markNotifSeen(`synth-log:${l.sequenceNumber}`);
        }
        for (const code of next.newlyUnlockedCardCodes || []) {
          markNotifSeen(`unlock:${code}`);
        }

        if (next.status === 'Finished') {
          setFinalCountdownSec(null);
          setShowResultModal(true);
        } else {
          setFinalCountdownSec(null);
          setShowResultModal(false);
        }
      } else if (next.version > prev.version) {
        const myDelta = next.viewer.lifePoints - prev.viewer.lifePoints;
        const oppDelta = next.opponent.lifePoints - prev.opponent.lifePoints;

        if (myDelta !== 0) {
          animateLpRoll(prev.viewer.lifePoints, next.viewer.lifePoints, setDisplayMyLp);
          const fxKey = Date.now();
          setMyLpFx({ delta: myDelta, key: fxKey });
          window.setTimeout(() => setMyLpFx((cur) => (cur?.key === fxKey ? null : cur)), 1400);
        }
        if (oppDelta !== 0) {
          animateLpRoll(prev.opponent.lifePoints, next.opponent.lifePoints, setDisplayOppLp);
          const fxKey = Date.now() + 1;
          setOppLpFx({ delta: oppDelta, key: fxKey });
          window.setTimeout(() => setOppLpFx((cur) => (cur?.key === fxKey ? null : cur)), 1400);
        }

        // 1. Compact non-blocking combat clash banner (5s hoặc biến mất khi thao tác)
        let clashTriggered = false;
        if (next.lastCombatClash && next.lastCombatClash.eventId > lastClashEventIdRef.current) {
          lastClashEventIdRef.current = next.lastCombatClash.eventId;
          clashTriggered = true;
          if (markNotifSeen(`clash:${next.lastCombatClash.eventId}`)) {
            setActiveClash(next.lastCombatClash);
          }
          audioService.playAttackClash(
            next.lastCombatClash.damageToDefenderLp,
            next.lastCombatClash.damageToAttackerLp,
            next.lastCombatClash.attackerDestroyed || next.lastCombatClash.defenderDestroyed
          );
        }

        // 2. Live battlefield effect visuals + Thông báo Tổng hợp chất chuyên biệt (chỉ hiện 1 lần)
        let synthesisNotifiedFromFx = false;
        if (next.lastEffectVisual && next.lastEffectVisual.eventId > lastEffectEventIdRef.current) {
          lastEffectEventIdRef.current = next.lastEffectVisual.eventId;
          const fx = next.lastEffectVisual;
          setActiveEffectFx(fx);
          window.setTimeout(() => {
            setActiveEffectFx((cur) => (cur?.eventId === fx.eventId ? null : cur));
          }, 2600);

          const isSynthEffect =
            fx.effectKind === 'Synthesis' || fx.headlineVi.toUpperCase().includes('TỔNG HỢP');

          if (isSynthEffect) {
            synthesisNotifiedFromFx = true;
            const def = catalogMap.get(fx.cardCode);
            showSynthesisBannerOnce(`synth-fx:${fx.eventId}`, {
              id: `fx-${fx.eventId}`,
              cardCode: fx.cardCode,
              cardName: fx.cardName,
              formula: fx.formula,
              artworkPath: def?.artworkPath || '',
              statText: fx.statDeltaText || (def ? `ATK ${def.baseAtk} / DEF ${def.baseDef}` : ''),
              headlineVi: `⚗️ ${fx.headlineVi}`,
              summaryVi: fx.detailVi,
            });
            pushToastOnce(`effect:${fx.eventId}`, `⚗️ Tổng hợp chất: ${fx.detailVi}`, 'effect');
          } else {
            pushToastOnce(`effect:${fx.eventId}`, `✨ ${fx.headlineVi}: ${fx.detailVi}`, 'effect');
          }

          if (fx.effectKind === 'TrapTrigger') audioService.playSfx('trapTrigger');
          else if (fx.effectKind === 'Shield') audioService.playSfx('shieldProtect');
          else if (fx.effectKind === 'StatBuff') audioService.playSfx('statBuff');
          else if (isSynthEffect) audioService.playSfx('synthesize');
        }

        // 3. Compound discovery unlock celebration (chỉ hiện 1 lần cho mỗi chất mở khóa)
        if (next.newlyUnlockedCardCodes && next.newlyUnlockedCardCodes.length > 0) {
          const freshCodes = next.newlyUnlockedCardCodes.filter((code) => markNotifSeen(`unlock:${code}`));
          if (freshCodes.length > 0) {
            audioService.playSfx('unlockCompound');
            const names = freshCodes
              .map((code) => {
                const def = catalogMap.get(code);
                return def ? `${def.name} (${def.formula})` : code;
              })
              .join(', ');
            pushTransientToast(`🎉 Đã mở khóa Hợp chất mới vào Bộ sưu tập: ${names}!`, 'unlock');
          }
        }

        // 4. Challenge question
        if (next.activeChallenge && next.activeChallenge.challengeInstanceId !== lastChallengeIdRef.current) {
          lastChallengeIdRef.current = next.activeChallenge.challengeInstanceId;
          audioService.playSfx('challengeOpen');
          pushToastOnce(
            `challenge:${next.activeChallenge.challengeInstanceId}`,
            '❓ Mở thẻ Thử Thách Hóa Học! Trả lời đúng trong 20s để nhận +300 LP!',
            'info'
          );
        } else if (!next.activeChallenge) {
          lastChallengeIdRef.current = null;
        }

        // 5. LP sound outside clash
        if (!clashTriggered) {
          if (oppDelta < 0) window.setTimeout(() => audioService.playLpDrain(Math.abs(oppDelta)), 100);
          else if (myDelta < 0) window.setTimeout(() => audioService.playLpDrain(Math.abs(myDelta)), 100);
        }
        if (myDelta > 0 || oppDelta > 0) {
          window.setTimeout(() => audioService.playSfx('lpHeal'), 130);
        }

        // 6. Quét log mới để bắt thông báo tổng hợp chất (phòng trường hợp AI tổng hợp rồi dùng phép khác đè LastEffectVisual)
        // và thông báo hành động đối thủ (mỗi log chỉ hiện 1 lần duy nhất)
        const prevMaxSeq = prev.recentLogs.length > 0 ? prev.recentLogs[prev.recentLogs.length - 1].sequenceNumber : 0;
        const newLogs = next.recentLogs.filter((l) => l.sequenceNumber > prevMaxSeq);

        const synthLogs = newLogs.filter((l) => l.actionType === 'Synthesize');
        if (synthLogs.length > 0 && !synthesisNotifiedFromFx) {
          const lastSynth = synthLogs[synthLogs.length - 1];
          showSynthesisBannerOnce(`synth-log:${lastSynth.sequenceNumber}`, {
            id: `log-${lastSynth.sequenceNumber}`,
            cardCode: '',
            cardName: 'Hợp chất mới',
            formula: '⚗️',
            artworkPath: '',
            statText: 'Tổng hợp thành công',
            headlineVi: '⚗️ TỔNG HỢP HỢP CHẤT!',
            summaryVi: lastSynth.summaryVi,
          });
          pushToastOnce(`log:${lastSynth.sequenceNumber}`, `⚗️ ${lastSynth.summaryVi}`, 'effect');
          audioService.playSfx('synthesize');
        }

        const oppLogs = newLogs.filter((l) => l.actorPlayerId === next.opponent.playerId);
        if (oppLogs.length > 0 && !clashTriggered) {
          const lastOpp = oppLogs[oppLogs.length - 1];
          if (lastOpp.actionType !== 'Synthesize' || !synthesisNotifiedFromFx) {
            pushToastOnce(`log:${lastOpp.sequenceNumber}`, `🔔 ${lastOpp.summaryVi}`, 'info');
          }
          if (lastOpp.actionType === 'Attack') audioService.playSfx('attack');
          else if (lastOpp.actionType === 'Synthesize') audioService.playSfx('synthesize');
          else if (lastOpp.actionType === 'SetTrap') audioService.playSfx('trapSet');
          else if (lastOpp.actionType === 'PlayElement') audioService.playSfx('cardPlace');
          else if (lastOpp.actionType === 'ActivateSpell') {
            audioService.playSfx(lastOpp.summaryVi.includes('Axit') ? 'acidSizzle' : 'spellCast');
          }
        }

        // 7. Challenge outcome SFX
        if (
          next.lastChallengeOutcome &&
          (!prev.lastChallengeOutcome ||
            next.viewer.challengesUsedThisMatch !== prev.viewer.challengesUsedThisMatch ||
            next.lastChallengeOutcome.questionCode !== prev.lastChallengeOutcome.questionCode)
        ) {
          audioService.playSfx(next.lastChallengeOutcome.isCorrect ? 'challengeCorrect' : 'challengeWrong');
        }

        // 8. Turn start & immediate card-refill SFX (phát âm rút bù liên tiếp khi Main Deck nạp đủ 5 lá trên tay)
        const drawnFromDeck = Math.max(0, prev.viewer.mainDeckCount - next.viewer.mainDeckCount);
        if (next.status === 'InProgress' && (drawnFromDeck > 0 || next.viewer.handCount > prev.viewer.handCount)) {
          const refillCount = Math.max(1, drawnFromDeck || next.viewer.handCount - prev.viewer.handCount);
          window.setTimeout(() => audioService.playCardRefill(refillCount), 170);
        }
        if (
          next.status === 'InProgress' &&
          next.activePlayerId === next.viewer.playerId &&
          (prev.activePlayerId !== next.viewer.playerId || next.turnNumber > prev.turnNumber)
        ) {
          window.setTimeout(() => audioService.playSfx('turnStart'), 160);
        }

        // 9. Khi trận đấu vừa kết thúc -> HIỆN THÔNG BÁO CUỐI CÙNG 5 GIÂY (gồm số điểm của đối thủ) trước khi mở bảng kết thúc trận!
        if (prev.status !== 'Finished' && next.status === 'Finished') {
          const won = next.winnerPlayerId === next.viewer.playerId;
          window.setTimeout(() => audioService.playSfx(won ? 'victory' : 'defeat'), 240);
          setShowResultModal(false);
          setFinalCountdownSec(5);
        }
      }

      prevSnapRef.current = next;
      setSnapshot(next);
      setMatchSec(next.matchRemainingSeconds);
      setTurnSec(next.turnRemainingSeconds);
      setAiDelaySec(next.aiAttackPending ? Math.max(1, next.aiAttackDelaySeconds || 5) : 0);

      if (next.currentPhase === 'DiscardPending' && next.activePlayerId === next.viewer.playerId) {
        setDiscardPickId((cur) =>
          cur && next.viewer.hand.some((c) => c.instanceId === cur)
            ? cur
            : next.suggestedDiscardCardInstanceId || next.viewer.hand[0]?.instanceId || null
        );
      } else {
        setDiscardPickId(null);
      }
    },
    [animateLpRoll, catalogMap, markNotifSeen, pushToastOnce, pushTransientToast, showSynthesisBannerOnce]
  );

  // Bộ đếm 5 giây cho Thông báo cuối cùng trước khi mở bảng Kết thúc trận
  useEffect(() => {
    if (finalCountdownSec === null) return;
    if (finalCountdownSec <= 0) {
      setFinalCountdownSec(null);
      setShowResultModal(true);
      return;
    }
    const t = window.setTimeout(() => {
      setFinalCountdownSec((prev) => (prev !== null ? prev - 1 : null));
    }, 1000);
    return () => window.clearTimeout(t);
  }, [finalCountdownSec]);

  useEffect(() => {
    void api.getCards().then((cards) => {
      const m = new Map<string, CardDefinitionDto>();
      for (const c of cards) m.set(c.cardCode, c);
      setCatalogMap(m);
    });
  }, []);

  useEffect(() => {
    if (!matchId) return;
    let mounted = true;
    seenNotifKeysRef.current = loadSeenNotificationKeys(matchId);
    dismissTransientNotifications();
    setSelectedHandId(null);
    setSelectedFieldId(null);
    setTargetingMode('none');
    setFinalCountdownSec(null);
    setShowResultModal(false);

    void api
      .getMatchSnapshot(matchId)
      .then((snap) => {
        if (mounted) applySnapshot(snap);
      })
      .catch((ex) => {
        if (mounted) setError(ex instanceof ApiError ? ex.message : 'Không tải được dữ liệu trận đấu.');
      });

    void signalRClient.joinMatchChannel(matchId).catch(() => {});

    const offSnap = signalRClient.onMatchSnapshot((snap) => {
      if (snap.matchId === matchId) applySnapshot(snap);
    });

    return () => {
      mounted = false;
      offSnap();
      dismissTransientNotifications();
    };
  }, [matchId, applySnapshot, dismissTransientNotifications]);

  // AI 5-second delay countdown & sync
  useEffect(() => {
    if (!snapshot || !snapshot.aiAttackPending || snapshot.status !== 'InProgress') return;
    let active = true;
    const tick = window.setInterval(() => setAiDelaySec((prev) => Math.max(0, prev - 1)), 1000);
    const poll = window.setInterval(() => {
      if (!active) return;
      void api
        .getMatchSnapshot(snapshot.matchId)
        .then((nextSnap) => {
          if (active) applySnapshot(nextSnap);
        })
        .catch(() => {});
    }, 1300);
    return () => {
      active = false;
      window.clearInterval(tick);
      window.clearInterval(poll);
    };
  }, [snapshot?.matchId, snapshot?.aiAttackPending, snapshot?.status, applySnapshot]);

  // Smooth 1s clock + resync on turn timeout
  useEffect(() => {
    if (!snapshot || snapshot.status !== 'InProgress') return;
    let active = true;
    const viewerTurn = snapshot.activePlayerId === snapshot.viewer.playerId;
    const t = window.setInterval(() => {
      if (!active) return;
      if (!snapshot.isUnlimitedMatchTime) {
        setMatchSec((v) => Math.max(0, v - 1));
      }
      setTurnSec((v) => {
        if (v <= 0) return 0;
        const nextVal = v - 1;
        if (viewerTurn && nextVal > 0 && nextVal <= 10) {
          audioService.playSfx('timerTick');
        }
        if (v === 1) {
          void api
            .getMatchSnapshot(snapshot.matchId)
            .then((nextSnap) => {
              if (active) applySnapshot(nextSnap);
            })
            .catch(() => {});
          return 0;
        }
        return nextVal;
      });
    }, 1000);
    return () => {
      active = false;
      window.clearInterval(t);
    };
  }, [snapshot, applySnapshot]);

  const sendCommand = useCallback(
    async (cmd: CommandRequestDto, sfx?: Parameters<typeof audioService.playSfx>[0]) => {
      if (!snapshot) return;
      // Khi người chơi thao tác -> ẩn toàn bộ thông báo cũ trước khi gửi lệnh mới
      dismissTransientNotifications();
      audioService.startBgmOnInteraction();
      setBusy(true);
      try {
        const updated = await api.submitCommand(snapshot.matchId, cmd);
        if (sfx) audioService.playSfx(sfx);
        applySnapshot(updated);
        setSelectedHandId(null);
        setSelectedFieldId(null);
        setTargetingMode('none');
      } catch (ex) {
        const msg = ex instanceof ApiError ? ex.message : 'Thao tác không hợp lệ.';
        setError(msg);
        pushTransientToast(`⚠ ${msg}`, 'error');
      } finally {
        setBusy(false);
      }
    },
    [snapshot, applySnapshot, dismissTransientNotifications, pushTransientToast]
  );

  const isViewerActiveTurn = snapshot ? snapshot.activePlayerId === snapshot.viewer.playerId : false;
  const isMyTurn = snapshot ? isViewerActiveTurn && snapshot.status === 'InProgress' : false;
  const isDiscardPendingForMe = Boolean(snapshot && isMyTurn && snapshot.currentPhase === 'DiscardPending');

  // Điều phối nhạc nền động theo nhịp độ trận đấu (Đấu trí 126 BPM / Kịch tính 138 BPM / Thử Thách 20s)
  useEffect(() => {
    if (!snapshot) return;
    if (snapshot.status === 'Finished') {
      audioService.setBgmScene('menu');
      return;
    }
    if (snapshot.activeChallenge) {
      audioService.setBgmScene('challenge');
      return;
    }
    const lowLp = snapshot.viewer.lifePoints <= 1500 || snapshot.opponent.lifePoints <= 1500;
    const urgentTurn = isMyTurn && turnSec > 0 && turnSec <= 10;
    audioService.setBgmScene(lowLp || urgentTurn ? 'climax' : 'battle');
  }, [
    snapshot?.status,
    snapshot?.activeChallenge?.challengeInstanceId,
    snapshot?.viewer.lifePoints,
    snapshot?.opponent.lifePoints,
    isMyTurn,
    turnSec,
  ]);

  const selectedHandCard = useMemo(
    () => snapshot?.viewer.hand.find((c) => c.instanceId === selectedHandId) || null,
    [snapshot, selectedHandId]
  );

  const selectedFieldCard = useMemo(
    () => snapshot?.viewer.monsterSlots.find((s) => s.card?.instanceId === selectedFieldId)?.card || null,
    [snapshot, selectedFieldId]
  );

  const visibleOutcome: ChallengeOutcomeDto | null = useMemo(() => {
    if (!snapshot?.lastChallengeOutcome) return null;
    const key = `${snapshot.matchId}_${snapshot.lastChallengeOutcome.questionCode}_${snapshot.viewer.challengesUsedThisMatch}`;
    return dismissedOutcomeKey === key ? null : snapshot.lastChallengeOutcome;
  }, [snapshot, dismissedOutcomeKey]);

  const inspectByCode = useCallback(
    (cardCode: string) => {
      dismissTransientNotifications();
      const def = catalogMap.get(cardCode);
      if (def) setInspectCard(def);
    },
    [catalogMap, dismissTransientNotifications]
  );

  const handlePlaySelectedHand = useCallback(
    async (preferredSlotIndex?: number) => {
      if (!snapshot || !selectedHandCard || !isMyTurn || isDiscardPendingForMe) return;

      if (selectedHandCard.category === 'Element') {
        await sendCommand(
          {
            commandType: 'PlayElement',
            cardInstanceId: selectedHandCard.instanceId,
            preferredPosition: playPosition,
            fieldSlotIndex: preferredSlotIndex,
          },
          'cardPlace'
        );
        return;
      }

      if (selectedHandCard.category === 'Trap') {
        await sendCommand(
          {
            commandType: 'SetTrap',
            cardInstanceId: selectedHandCard.instanceId,
            fieldSlotIndex: preferredSlotIndex,
          },
          'trapSet'
        );
        return;
      }

      if (selectedHandCard.category === 'Challenge') {
        await sendCommand({ commandType: 'ActivateChallenge', cardInstanceId: selectedHandCard.instanceId }, 'challengeOpen');
        return;
      }

      if (selectedHandCard.category === 'Balance') {
        dismissTransientNotifications();
        audioService.playSfx('click');
        setShowSynthesis(true);
        return;
      }

      if (selectedHandCard.category === 'Spell') {
        if (selectedHandCard.sourceCardId === 18) {
          const validOpp = snapshot.opponent.monsterSlots
            .filter((s) => s.card && !s.card.isFaceDown && ['Mg', 'Al', 'Zn', 'Fe'].includes(s.card.formula))
            .map((s) => s.card!);
          if (validOpp.length > 1) {
            dismissTransientNotifications();
            audioService.playSfx('cardSelect');
            setTargetingMode('acidSpell');
            pushTransientToast('Chọn 1 kim loại đứng trước H (Mg, Al, Zn, Fe) trên sân đối thủ cho Axit loãng.', 'info');
            return;
          }
          await sendCommand(
            {
              commandType: 'ActivateSpell',
              cardInstanceId: selectedHandCard.instanceId,
              targetCardInstanceId: validOpp[0]?.instanceId,
            },
            'acidSizzle'
          );
          return;
        }

        if (selectedHandCard.sourceCardId === 19) {
          const ownCompounds = snapshot.viewer.monsterSlots.filter((s) => s.card?.category === 'Compound').map((s) => s.card!);
          if (ownCompounds.length > 1) {
            dismissTransientNotifications();
            audioService.playSfx('cardSelect');
            setTargetingMode('electrolysis');
            pushTransientToast('Chọn 1 Hợp chất của bạn trên sân để Điện phân hoàn trả nguyên liệu.', 'info');
            return;
          }
          await sendCommand(
            {
              commandType: 'ActivateSpell',
              cardInstanceId: selectedHandCard.instanceId,
              targetCardInstanceId: ownCompounds[0]?.instanceId,
            },
            'electrolysisZap'
          );
          return;
        }

        if (selectedHandCard.sourceCardId === 20) {
          const oppTraps = snapshot.opponent.spellTrapSlots.filter((s) => s.card && s.card.isFaceDown).map((s) => s.card!);
          if (oppTraps.length > 1) {
            dismissTransientNotifications();
            audioService.playSfx('cardSelect');
            setTargetingMode('litmus');
            pushTransientToast('Chọn 1 lá Phép/Bẫy đang úp của đối thủ để Quỳ tím kiểm tra.', 'info');
            return;
          }
          await sendCommand(
            {
              commandType: 'ActivateSpell',
              cardInstanceId: selectedHandCard.instanceId,
              targetCardInstanceId: oppTraps[0]?.instanceId,
            },
            'spellCast'
          );
          return;
        }

        await sendCommand({ commandType: 'ActivateSpell', cardInstanceId: selectedHandCard.instanceId }, 'spellCast');
      }
    },
    [
      snapshot,
      selectedHandCard,
      isMyTurn,
      isDiscardPendingForMe,
      playPosition,
      sendCommand,
      dismissTransientNotifications,
      pushTransientToast,
    ]
  );

  // Nút TẤN CÔNG: chỉ cần ấn 1 lần (đánh trực tiếp hoặc đánh ngay nếu đối thủ chỉ có 1 mục tiêu hợp lệ)
  const handleAttackButton = useCallback(async () => {
    if (!snapshot || !isMyTurn || isDiscardPendingForMe) return;
    dismissTransientNotifications();

    if (snapshot.turnNumber < 2) {
      pushTransientToast('⚠ Người đi trước không được tấn công ở Lượt 1.', 'error');
      return;
    }

    if (snapshot.viewer.attacksUsedThisTurn >= 1) {
      pushTransientToast('⚠ Quy định: Mỗi lượt chỉ được tấn công tối đa 1 lần.', 'error');
      return;
    }

    const attacker =
      selectedFieldCard ||
      snapshot.viewer.monsterSlots.find(
        (s) => s.card && s.card.position === 'Attack' && !s.card.hasAttackedThisTurn && !s.card.cannotAttackNextTurn
      )?.card;

    if (!attacker) {
      pushTransientToast('⚠ Chọn 1 lá ở Thế Công chưa tấn công trên sân của bạn.', 'error');
      return;
    }

    setSelectedFieldId(attacker.instanceId);
    const oppMonsters = snapshot.opponent.monsterSlots.filter((s) => s.card).map((s) => s.card!);
    const isSodium = attacker.sourceCardId === 4;
    const canDirect =
      oppMonsters.length === 0 || (isSodium && oppMonsters.every((m) => !m.isFaceDown && m.sourceCardId === 26));

    if (canDirect) {
      await sendCommand({ commandType: 'Attack', cardInstanceId: attacker.instanceId });
      return;
    }

    const validTargets = oppMonsters.filter((m) => !(isSodium && !m.isFaceDown && m.sourceCardId === 26));
    if (validTargets.length === 1) {
      await sendCommand({
        commandType: 'Attack',
        cardInstanceId: attacker.instanceId,
        targetCardInstanceId: validTargets[0].instanceId,
      });
      return;
    }

    setTargetingMode('attack');
    pushTransientToast(`Chọn 1 mục tiêu trên sân đối thủ cho ${attacker.name} (ATK ${attacker.effectiveAtk}).`, 'info');
  }, [
    snapshot,
    isMyTurn,
    isDiscardPendingForMe,
    selectedFieldCard,
    sendCommand,
    dismissTransientNotifications,
    pushTransientToast,
  ]);

  // Nút KẾT LƯỢT: nhấn 1 lần kết thúc lượt ngay lập tức, KHÔNG cần xác nhận lại
  const handleEndTurnImmediate = useCallback(() => {
    if (!snapshot || !isMyTurn || isDiscardPendingForMe || snapshot.currentPhase === 'ChallengePending') return;
    void sendCommand({ commandType: 'EndTurn' }, 'endTurn');
  }, [snapshot, isMyTurn, isDiscardPendingForMe, sendCommand]);

  // ============================================================================
  // KEYBOARD SHORTCUTS (1-6, S, A, D, E, I, Enter, Esc, M)
  // ============================================================================
  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement | null;
      if (
        target &&
        (target.tagName === 'INPUT' ||
          target.tagName === 'TEXTAREA' ||
          target.tagName === 'SELECT' ||
          target.isContentEditable)
      ) {
        return;
      }

      const key = e.key.toLowerCase();

      if (e.key === 'Escape') {
        dismissTransientNotifications();
        if (inspectCard) {
          setInspectCard(null);
          return;
        }
        if (showSynthesis) {
          setShowSynthesis(false);
          return;
        }
        if (showSettings) {
          setShowSettings(false);
          return;
        }
        if (showGuideModal) {
          setShowGuideModal(false);
          return;
        }
        if (showShortcutsModal) {
          setShowShortcutsModal(false);
          return;
        }
        if (showLogDrawer) {
          setShowLogDrawer(false);
          return;
        }
        if (graveModalOwner) {
          setGraveModalOwner(null);
          return;
        }
        setTargetingMode('none');
        setSelectedHandId(null);
        setSelectedFieldId(null);
        return;
      }

      if (key === 'm') {
        e.preventDefault();
        dismissTransientNotifications();
        const nextAudio = audioService.toggleMasterMute();
        void api.updateAudio(nextAudio).catch(() => {});
        pushTransientToast(
          nextAudio.masterMuted ? '🔇 Đã tắt toàn bộ âm thanh (Master Mute).' : '🔊 Đã bật lại âm thanh.',
          'info'
        );
        return;
      }

      if (!snapshot || snapshot.status !== 'InProgress') return;
      if (showSynthesis || showSettings || showGuideModal || showShortcutsModal || snapshot.activeChallenge) return;

      if (isDiscardPendingForMe ? /^[1-9]$/.test(key) : /^[1-6]$/.test(key)) {
        const idx = Number(key) - 1;
        const card = snapshot.viewer.hand[idx];
        if (card) {
          e.preventDefault();
          dismissTransientNotifications();
          audioService.playSfx('cardSelect');
          if (isDiscardPendingForMe) {
            setDiscardPickId(card.instanceId);
          } else {
            setSelectedFieldId(null);
            setTargetingMode('none');
            setSelectedHandId((prev) => (prev === card.instanceId ? null : card.instanceId));
          }
        }
        return;
      }

      if (key === 'i') {
        const discardCard = isDiscardPendingForMe
          ? snapshot.viewer.hand.find((c) => c.instanceId === discardPickId) || null
          : null;
        const card = discardCard || selectedHandCard || selectedFieldCard;
        if (card) {
          e.preventDefault();
          inspectByCode(card.cardCode);
        }
        return;
      }

      if (!isMyTurn || busy) return;

      if (isDiscardPendingForMe) {
        if (e.key === 'Enter' && discardPickId) {
          e.preventDefault();
          void sendCommand({ commandType: 'DiscardCard', cardInstanceId: discardPickId }, 'click');
        }
        return;
      }

      if (key === 's' && snapshot.currentPhase === 'Action') {
        e.preventDefault();
        dismissTransientNotifications();
        setShowSynthesis(true);
        return;
      }

      if (key === 'a') {
        e.preventDefault();
        dismissTransientNotifications();
        if (selectedHandCard?.category === 'Element') {
          setPlayPosition('Attack');
          pushTransientToast('Đã chọn thế đặt bài: ⚔ Thế Công.', 'info');
        } else {
          void handleAttackButton();
        }
        return;
      }

      if (key === 'd') {
        e.preventDefault();
        dismissTransientNotifications();
        if (selectedHandCard?.category === 'Element') {
          setPlayPosition('Defense');
          pushTransientToast('Đã chọn thế đặt bài: 🛡️ Thế Thủ (Úp bài).', 'info');
        } else if (
          selectedFieldCard &&
          snapshot.currentPhase === 'Action' &&
          !selectedFieldCard.hasChangedPositionThisTurn &&
          !selectedFieldCard.hasAttackedThisTurn
        ) {
          void sendCommand({ commandType: 'ChangePosition', cardInstanceId: selectedFieldCard.instanceId }, 'positionChange');
        }
        return;
      }

      // E: Kết thúc lượt ngay lập tức (1 lần nhấn)
      if (key === 'e') {
        e.preventDefault();
        handleEndTurnImmediate();
        return;
      }

      if (e.key === 'Enter') {
        if (selectedHandCard && snapshot.currentPhase === 'Action') {
          e.preventDefault();
          void handlePlaySelectedHand();
        }
      }
    };

    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [
    snapshot,
    isMyTurn,
    busy,
    isDiscardPendingForMe,
    discardPickId,
    selectedHandCard,
    selectedFieldCard,
    inspectCard,
    showSynthesis,
    showSettings,
    showGuideModal,
    showShortcutsModal,
    showLogDrawer,
    graveModalOwner,
    inspectByCode,
    handleAttackButton,
    handlePlaySelectedHand,
    handleEndTurnImmediate,
    sendCommand,
    dismissTransientNotifications,
    pushTransientToast,
  ]);

  const handleOpponentCardClick = async (target: CardInstanceViewDto) => {
    const isHiddenOpp = target.isFaceDown && target.cardCode === 'HIDDEN';

    if (!snapshot || !isMyTurn || isDiscardPendingForMe) {
      if (!isHiddenOpp) inspectByCode(target.cardCode);
      return;
    }

    if (targetingMode === 'attack' && selectedFieldId) {
      await sendCommand({
        commandType: 'Attack',
        cardInstanceId: selectedFieldId,
        targetCardInstanceId: target.instanceId,
      });
      return;
    }

    if (targetingMode === 'acidSpell' && selectedHandId) {
      await sendCommand(
        { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: target.instanceId },
        'acidSizzle'
      );
      return;
    }

    if (!isHiddenOpp) inspectByCode(target.cardCode);
  };

  const handleOwnFieldCardClick = async (card: CardInstanceViewDto) => {
    if (isDiscardPendingForMe) return;
    dismissTransientNotifications();

    if (targetingMode === 'electrolysis' && selectedHandId) {
      await sendCommand(
        { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: card.instanceId },
        'electrolysisZap'
      );
      return;
    }
    if (targetingMode === 'allyBoost' && selectedFieldId) {
      await sendCommand(
        { commandType: 'ActivateCardEffect', cardInstanceId: selectedFieldId, targetCardInstanceId: card.instanceId },
        'statBuff'
      );
      return;
    }

    audioService.playSfx('cardSelect');
    setTargetingMode('none');
    setSelectedHandId(null);
    setSelectedFieldId((prev) => (prev === card.instanceId ? null : card.instanceId));
  };

  const handleRematch = async () => {
    if (!snapshot) return;
    dismissTransientNotifications();
    setBusy(true);
    try {
      const fresh = await api.rematch(snapshot.matchId);
      setDismissedOutcomeKey(null);
      setFinalCountdownSec(null);
      setShowResultModal(false);
      navigate(`/dau-tri-the-bai-hoa-hoc/tran-dau/${fresh.matchId}`);
    } catch (ex) {
      setError(ex instanceof ApiError ? ex.message : 'Không thể tạo trận đấu lại.');
    } finally {
      setBusy(false);
    }
  };

  if (!snapshot) {
    return (
      <div className="arena-root" style={{ alignItems: 'center', justifyContent: 'center', padding: 30 }}>
        {error ? (
          <div className="lab-panel" style={{ maxWidth: 460 }}>
            <div className="error-banner">{error}</div>
            <button className="btn btn-primary" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')}>
              ← Về trang chủ
            </button>
          </div>
        ) : (
          <div className="lab-panel">⚛ Đang tải bàn đấu Hóa Học Chiến Thuật...</div>
        )}
      </div>
    );
  }

  const oppLpPct = Math.min(100, (displayOppLp / snapshot.opponent.maxLifePoints) * 100);
  const myLpPct = Math.min(100, (displayMyLp / snapshot.viewer.maxLifePoints) * 100);
  const canActivateSelectedFieldEffect =
    selectedFieldCard && [2, 13, 32].includes(selectedFieldCard.sourceCardId) && isMyTurn && snapshot.currentPhase === 'Action';

  const isSlotFxHighlighted = (ownerId: string, slotIndex: number, isSpellTrap = false) => {
    if (!activeEffectFx) return false;
    if (isSpellTrap && activeEffectFx.effectKind === 'TrapTrigger' && activeEffectFx.actorPlayerId === ownerId) {
      return activeEffectFx.sourceSlotIndex === slotIndex;
    }
    if (!isSpellTrap) {
      if (activeEffectFx.targetPlayerId === ownerId && activeEffectFx.targetSlotIndex === slotIndex) return true;
      if (
        activeEffectFx.effectKind === 'Synthesis' &&
        activeEffectFx.actorPlayerId === ownerId &&
        activeEffectFx.targetSlotIndex === slotIndex
      )
        return true;
    }
    return false;
  };

  return (
    <div className="arena-root">
      {/* THÔNG BÁO NHỎ BÊN PHẢI MÀN HÌNH (CHỈ HIỆN 1 LẦN, TỰ ẨN SAU 5s HOẶC KHI THAO TÁC) */}
      <div className="arena-toast-stack" aria-live="polite">
        {toasts.map((t) => (
          <div
            key={t.id}
            className={`arena-toast-item ${t.kind}`}
            onClick={() => dismissSingleToast(t.id)}
            title="Tự đóng sau 5s hoặc nhấn để đóng"
          >
            <span>{t.text}</span>
            <button
              type="button"
              style={{ background: 'none', border: 'none', color: '#cde8ff', cursor: 'pointer', fontWeight: 800 }}
              onClick={(e) => {
                e.stopPropagation();
                dismissSingleToast(t.id);
              }}
            >
              ✕
            </button>
          </div>
        ))}
      </div>

      {/* BANNER THÔNG BÁO TỔNG HỢP CHẤT CHUYÊN BIỆT (5s HOẶC ẨN NGAY KHI THAO TÁC) */}
      {synthesisBanner && !activeClash && (
        <div className="synthesis-banner-anchor" role="status" aria-live="polite">
          <div
            key={synthesisBanner.id}
            className="synthesis-banner-card"
            onClick={() => setSynthesisBanner(null)}
            title="Tự đóng sau 5s hoặc nhấn để đóng ngay"
          >
            <div className="clash-mini-card" style={{ borderColor: '#d4a6ff', width: 46 }}>
              <CardArtBox
                artworkPath={synthesisBanner.artworkPath}
                name={synthesisBanner.cardName}
                formula={synthesisBanner.formula}
                compact
              />
            </div>
            <div style={{ flex: 1, minWidth: 0 }}>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
                <span style={{ fontWeight: 900, fontSize: 14, color: '#ecd1ff' }}>{synthesisBanner.headlineVi}</span>
                {synthesisBanner.statText && (
                  <span style={{ fontFamily: 'var(--font-mono)', fontSize: 11, fontWeight: 800, color: '#78f7b6' }}>
                    {synthesisBanner.statText}
                  </span>
                )}
              </div>
              <div style={{ fontSize: 12, color: '#eaf5ff', marginTop: 3, lineHeight: 1.35 }}>
                {synthesisBanner.summaryVi}
              </div>
            </div>
            <div key={`synth-bar-${synthesisBanner.id}`} className="clash-timer-bar" />
          </div>
        </div>
      )}

      <div className="arena-stage">
        {/* ROW 1: TOP HUD */}
        <div className="arena-top-hud">
          {/* Opponent HUD */}
          <div
            className={`hud-player-box opponent ${
              snapshot.activePlayerId === snapshot.opponent.playerId && snapshot.status === 'InProgress' ? 'active-turn' : ''
            } ${oppLpFx ? (oppLpFx.delta < 0 ? 'lp-hit' : 'lp-heal') : ''} ${
              snapshot.opponent.lifePoints > 0 && snapshot.opponent.lifePoints <= 1000 ? 'low-lp-danger' : ''
            }`}
          >
            {oppLpFx && (
              <span key={oppLpFx.key} className={`lp-delta-popup ${oppLpFx.delta < 0 ? 'damage' : 'heal'}`}>
                {oppLpFx.delta > 0 ? `+${oppLpFx.delta.toLocaleString('vi-VN')}` : oppLpFx.delta.toLocaleString('vi-VN')} LP
              </span>
            )}
            <img
              className="hud-avatar"
              src={resolveAvatarSrc(snapshot.opponent.avatarKey, 'avatar-opponent')}
              alt={snapshot.opponent.displayName}
            />
            <div className="hud-info">
              <div className="hud-name-row">
                <span className="hud-name">{snapshot.opponent.displayName}</span>
                <span style={{ fontSize: 10, color: snapshot.opponent.isConnected ? '#3cf596' : '#ff9490' }}>
                  ● {snapshot.opponent.isAi ? 'AI' : snapshot.opponent.isConnected ? 'Online' : 'Mất kết nối'}
                </span>
              </div>
              <div className="hud-rank-row">
                <span className="hud-rank">
                  <img src="/assets/arena/icon-star.svg" alt="" width={13} height={13} />
                  {snapshot.opponent.rankTier}
                </span>
                <span className="hud-lp-text">
                  {displayOppLp.toLocaleString('vi-VN')} / {snapshot.opponent.maxLifePoints.toLocaleString('vi-VN')} LP
                </span>
              </div>
              <div className="lp-track opp">
                <div className="lp-fill opp" style={{ width: `${oppLpPct}%` }} />
              </div>
            </div>
          </div>

          {/* Center Title + Mode + Match Clock */}
          <div className="hud-center-banner">
            <div className="hud-game-title">HÓA HỌC CHIẾN THUẬT</div>
            <div className="hud-mode-pill">{formatModeBadge(snapshot.mode)}</div>
            <div
              className="hud-match-clock"
              title={snapshot.isUnlimitedMatchTime ? 'Không giới hạn tổng thời gian trận' : 'Thời gian trận còn lại'}
            >
              <img src="/assets/arena/icon-clock.svg" alt="" width={17} height={17} />
              <span>{snapshot.isUnlimitedMatchTime ? '∞ Không giới hạn' : formatClock(matchSec)}</span>
            </div>
          </div>

          {/* Right Deck & Grave Counters + Quick Tools */}
          <div className="hud-deck-summary">
            <div className="hud-pile-stat">
              <img src="/assets/arena/icon-deck.svg" alt="" />
              <div>
                <div className="hud-pile-label">BỘ BÀI</div>
                <div className="hud-pile-val">{String(snapshot.viewer.mainDeckCount).padStart(2, '0')}</div>
              </div>
            </div>
            <div
              className="hud-pile-stat"
              style={{ cursor: 'pointer' }}
              onClick={() => {
                dismissTransientNotifications();
                setGraveModalOwner('viewer');
              }}
            >
              <img src="/assets/arena/icon-grave.svg" alt="" />
              <div>
                <div className="hud-pile-label">MỘ</div>
                <div className="hud-pile-val">{String(snapshot.viewer.graveyard.length).padStart(2, '0')}</div>
              </div>
            </div>
            <button
              className="btn btn-ghost btn-sm"
              onClick={() => {
                dismissTransientNotifications();
                setShowShortcutsModal(true);
              }}
              title="Bảng phím tắt chiến thuật"
            >
              ⌨
            </button>
            <button
              className="btn btn-ghost btn-sm"
              onClick={() => {
                dismissTransientNotifications();
                setShowSettings(true);
              }}
              title="Cài đặt / Âm thanh / Tạm dừng"
            >
              ⚙
            </button>
          </div>
        </div>

        {/* Opponent Disconnect Grace Countdown */}
        {!snapshot.opponent.isAi && !snapshot.opponent.isConnected && snapshot.status === 'InProgress' && (
          <div className="disconnect-warning-banner">
            ⚠ Đối thủ <strong>{snapshot.opponent.displayName}</strong> vừa mất kết nối — đang chờ kết nối lại
            {snapshot.opponentReconnectRemainingSeconds != null
              ? ` (còn ${snapshot.opponentReconnectRemainingSeconds} giây)`
              : '...'}
          </div>
        )}

        {snapshot.aiAttackPending && (
          <div className="ai-delay-banner">
            <span>
              🤖 <strong>{snapshot.opponent.displayName}</strong> đã đặt bài lên sân — chuẩn bị tấn công sau{' '}
              <strong className="ai-delay-sec">{aiDelaySec > 0 ? `${aiDelaySec} giây` : 'ngay lập tức'}</strong>...
            </span>
          </div>
        )}

        {/* ROW 2: OPPONENT FIELD — [DECK] [2 SPELL/TRAP SLOTS + 5 MONSTER SLOTS] [GRAVE] */}
        <div className="arena-field-row">
          <div className="side-pile">
            <div className="pile-card-box pile-deck">
              <div className="pile-inner" style={{ borderColor: '#6be4ff', background: '#0b3c68' }}>
                <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={30} height={30} />
                <span style={{ fontSize: 9.5, fontWeight: 800 }}>TAY: {snapshot.opponent.handCount}</span>
              </div>
            </div>
            <span className="pile-label">BỘ BÀI · {snapshot.opponent.mainDeckCount}</span>
          </div>

          <div className="field-center-stack">
            <div className="spell-trap-row-wrap">
              <div className="spell-trap-row">
                {snapshot.opponent.spellTrapSlots.map((slot) => {
                  const stCard = slot.card;
                  const canLitmus = Boolean(stCard && stCard.isFaceDown && targetingMode === 'litmus' && selectedHandId);
                  const fxOn = isSlotFxHighlighted(snapshot.opponent.playerId, slot.slotIndex, true);
                  return (
                    <div
                      key={slot.slotIndex}
                      className={`st-slot ${stCard ? 'occupied' : ''} ${canLitmus ? 'targetable' : ''} ${fxOn ? 'fx-active' : ''}`}
                      onClick={() => {
                        if (canLitmus && stCard && selectedHandId) {
                          void sendCommand(
                            { commandType: 'ActivateSpell', cardInstanceId: selectedHandId, targetCardInstanceId: stCard.instanceId },
                            'spellCast'
                          );
                        } else if (stCard && !stCard.isFaceDown) {
                          inspectByCode(stCard.cardCode);
                        }
                      }}
                      title={
                        stCard
                          ? stCard.isFaceDown
                            ? `Ô Phép/Bẫy #${slot.slotIndex + 1}: Bài bẫy đang úp`
                            : `${stCard.name} (${stCard.formula})`
                          : `Ô Phép/Bẫy #${slot.slotIndex + 1} (Trống)`
                      }
                    >
                      <span className="st-slot-idx">#{slot.slotIndex + 1}</span>
                      {stCard ? (
                        stCard.isFaceDown ? (
                          <>
                            <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={18} height={18} />
                            <span className="st-slot-badge">BẪY ÚP</span>
                          </>
                        ) : (
                          <>
                            <span className="st-slot-badge">NGỬA</span>
                            <span className="st-slot-name">{stCard.name}</span>
                          </>
                        )
                      ) : (
                        <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={18} height={18} style={{ opacity: 0.35 }} />
                      )}
                    </div>
                  );
                })}
              </div>
              <span className="st-zone-caption">
                PHÉP / BẪY ĐỐI THỦ ({snapshot.opponent.spellTrapSlots.filter((s) => s.card).length}/2)
              </span>
            </div>

            <div className="monster-slots-group">
              {snapshot.opponent.monsterSlots.map((slot) => {
                const card = slot.card;
                const isHiddenOpp = Boolean(card && card.isFaceDown && card.cardCode === 'HIDDEN');
                const isTargetable =
                  Boolean(card) &&
                  ((targetingMode === 'attack' &&
                    !(selectedFieldCard?.sourceCardId === 4 && !isHiddenOpp && card?.sourceCardId === 26)) ||
                    (targetingMode === 'acidSpell' &&
                      Boolean(card && !isHiddenOpp && ['Mg', 'Al', 'Zn', 'Fe'].includes(card.formula))));
                const fxOn = isSlotFxHighlighted(snapshot.opponent.playerId, slot.slotIndex, false);
                return (
                  <div key={slot.slotIndex} className={`monster-slot ${fxOn ? 'fx-active' : ''}`}>
                    <div className="monster-slot-corner" />
                    {fxOn && activeEffectFx?.statDeltaText && (
                      <span className="slot-fx-badge">{activeEffectFx.statDeltaText}</span>
                    )}
                    {card ? (
                      <FieldMonsterCard
                        card={card}
                        selected={false}
                        targetable={isTargetable}
                        onClick={() => void handleOpponentCardClick(card)}
                        onInspect={isHiddenOpp ? undefined : () => inspectByCode(card.cardCode)}
                      />
                    ) : (
                      <img className="slot-emblem" src="/assets/arena/emblem-atom-slot.svg" alt="" />
                    )}
                  </div>
                );
              })}
            </div>
          </div>

          <div
            className="side-pile"
            onClick={() => {
              dismissTransientNotifications();
              setGraveModalOwner('opponent');
            }}
          >
            <div className="pile-card-box pile-grave">
              <img src="/assets/arena/icon-grave.svg" alt="" width={28} height={28} />
              <span style={{ fontSize: 9, fontWeight: 800, color: '#dce8fa' }}>
                {snapshot.opponent.graveyard.length} LÁ BỎ
              </span>
            </div>
            <span className="pile-label">MỘ ĐỐI THỦ</span>
          </div>
        </div>

        {/* ROW 3: CENTER DIVIDER */}
        <div className="arena-divider">
          <span className="divider-arrows">❯❯❯</span>
          <span className="divider-title">
            BÀN ĐẤU 5×2 · PHA {formatPhaseVi(snapshot.currentPhase, snapshot.handLimit || 6)}
            {snapshot.status === 'Paused' && ' · ⏸ TẠM DỪNG'}
            {snapshot.viewer.heatingActiveThisTurn && ' · 🔥 ĐUN NÓNG ĐANG BẬT'}
          </span>
          <span className="divider-arrows">❮❮❮</span>
        </div>

        {/* ROW 4: PLAYER FIELD */}
        <div className="arena-field-row">
          <div className="side-pile">
            <div className="pile-card-box pile-deck">
              <div className="pile-inner" style={{ borderColor: '#6be4ff', background: '#0b3c68' }}>
                <img src="/assets/arena/emblem-atom-deck.svg" alt="" width={32} height={32} />
                <span style={{ fontSize: 10, fontWeight: 800 }}>{snapshot.viewer.mainDeckCount} LÁ</span>
              </div>
            </div>
            <span className="pile-label">BỘ BÀI CỦA BẠN</span>
          </div>

          <div className="field-center-stack">
            <div className="monster-slots-group">
              {snapshot.viewer.monsterSlots.map((slot) => {
                const card = slot.card;
                const canDropHere =
                  !card &&
                  isMyTurn &&
                  !isDiscardPendingForMe &&
                  selectedHandCard?.category === 'Element' &&
                  !snapshot.viewer.elementPlayedThisTurn;
                const fxOn = isSlotFxHighlighted(snapshot.viewer.playerId, slot.slotIndex, false);
                return (
                  <div
                    key={slot.slotIndex}
                    className={`monster-slot ${canDropHere ? 'can-place' : ''} ${fxOn ? 'fx-active' : ''}`}
                    onClick={() => {
                      if (canDropHere) void handlePlaySelectedHand(slot.slotIndex);
                    }}
                  >
                    <div className="monster-slot-corner" />
                    {fxOn && activeEffectFx && (
                      <span className="slot-fx-badge">{activeEffectFx.statDeltaText || activeEffectFx.formula}</span>
                    )}
                    {card ? (
                      <FieldMonsterCard
                        card={card}
                        selected={selectedFieldId === card.instanceId}
                        targetable={targetingMode === 'electrolysis' || targetingMode === 'allyBoost'}
                        onClick={() => void handleOwnFieldCardClick(card)}
                        onInspect={() => inspectByCode(card.cardCode)}
                      />
                    ) : (
                      <img className="slot-emblem" src="/assets/arena/emblem-atom-slot.svg" alt="" />
                    )}
                  </div>
                );
              })}
            </div>

            <div className="spell-trap-row-wrap">
              <div className="spell-trap-row">
                {snapshot.viewer.spellTrapSlots.map((slot) => {
                  const stCard = slot.card;
                  const canPlaceTrapHere =
                    !stCard &&
                    isMyTurn &&
                    !isDiscardPendingForMe &&
                    snapshot.currentPhase === 'Action' &&
                    selectedHandCard?.category === 'Trap' &&
                    !snapshot.viewer.spellOrTrapPlayedThisTurn;
                  const fxOn = isSlotFxHighlighted(snapshot.viewer.playerId, slot.slotIndex, true);
                  return (
                    <div
                      key={slot.slotIndex}
                      className={`st-slot ${stCard ? 'occupied' : ''} ${canPlaceTrapHere ? 'can-place' : ''} ${fxOn ? 'fx-active' : ''}`}
                      onClick={() => {
                        if (canPlaceTrapHere) void handlePlaySelectedHand(slot.slotIndex);
                        else if (stCard) inspectByCode(stCard.cardCode);
                      }}
                      title={
                        stCard
                          ? `${stCard.name} (${stCard.isFaceDown ? 'Đang úp' : 'Đang ngửa'}) — Nhấn xem chi tiết`
                          : canPlaceTrapHere
                          ? `Nhấn úp bài bẫy vào ô #${slot.slotIndex + 1}`
                          : `Ô Phép / Bẫy #${slot.slotIndex + 1} (Trống)`
                      }
                    >
                      <span className="st-slot-idx">#{slot.slotIndex + 1}</span>
                      {stCard ? (
                        <>
                          <span className="st-slot-badge">{stCard.isFaceDown ? '🔒 ÚP' : 'NGỬA'}</span>
                          <span className="st-slot-name">{stCard.name}</span>
                        </>
                      ) : (
                        <img src="/assets/arena/emblem-atom-purple.svg" alt="" width={18} height={18} style={{ opacity: 0.35 }} />
                      )}
                    </div>
                  );
                })}
              </div>
              <span className="st-zone-caption">
                PHÉP / BẪY CỦA BẠN ({snapshot.viewer.spellTrapSlots.filter((s) => s.card).length}/2)
              </span>
            </div>
          </div>

          <div
            className="side-pile"
            onClick={() => {
              dismissTransientNotifications();
              setGraveModalOwner('viewer');
            }}
          >
            <div className="pile-card-box pile-grave">
              <img src="/assets/arena/icon-grave.svg" alt="" width={28} height={28} />
              <span style={{ fontSize: 9, fontWeight: 800, color: '#dce8fa' }}>
                {snapshot.viewer.graveyard.length} LÁ BỎ
              </span>
            </div>
            <span className="pile-label">MỘ CỦA BẠN</span>
          </div>
        </div>

        {/* Contextual Bar (KHÔNG còn thanh xác nhận kết thúc lượt) */}
        {(selectedHandCard || selectedFieldCard || targetingMode !== 'none') && !isDiscardPendingForMe && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              gap: 10,
              flexWrap: 'wrap',
              padding: '6px 12px',
              borderRadius: 8,
              background: 'rgba(13, 35, 70, 0.94)',
              border: '1.5px solid var(--cat-element)',
              fontSize: 12,
            }}
          >
            {selectedHandCard && (
              <>
                <strong>
                  Đang chọn trên tay: {selectedHandCard.name} ({selectedHandCard.formula})
                </strong>
                {selectedHandCard.category === 'Element' && (
                  <>
                    <button
                      className={`btn btn-sm ${playPosition === 'Attack' ? 'btn-danger' : 'btn-ghost'}`}
                      onClick={() => {
                        dismissTransientNotifications();
                        setPlayPosition('Attack');
                      }}
                    >
                      ⚔ Thế Công <kbd>A</kbd>
                    </button>
                    <button
                      className={`btn btn-sm ${playPosition === 'Defense' ? 'btn-primary' : 'btn-ghost'}`}
                      onClick={() => {
                        dismissTransientNotifications();
                        setPlayPosition('Defense');
                      }}
                    >
                      🛡️ Thế Thủ (Úp) <kbd>D</kbd>
                    </button>
                  </>
                )}
                <button className="btn btn-ghost btn-sm" onClick={() => inspectByCode(selectedHandCard.cardCode)}>
                  🔍 Chi tiết <kbd>I</kbd>
                </button>
              </>
            )}

            {selectedFieldCard && (
              <>
                <strong>
                  Trên sân: {selectedFieldCard.name} (ATK {selectedFieldCard.effectiveAtk} / DEF {selectedFieldCard.effectiveDef})
                </strong>
                {isMyTurn &&
                  snapshot.currentPhase === 'Action' &&
                  !selectedFieldCard.hasChangedPositionThisTurn &&
                  !selectedFieldCard.hasAttackedThisTurn && (
                    <button
                      className="btn btn-primary btn-sm"
                      disabled={busy}
                      onClick={() =>
                        void sendCommand({ commandType: 'ChangePosition', cardInstanceId: selectedFieldCard.instanceId }, 'positionChange')
                      }
                    >
                      🔄 Đổi sang {selectedFieldCard.position === 'Attack' ? 'Thủ (Giữ ngửa)' : 'Công (Lật ngửa)'} <kbd>D</kbd>
                    </button>
                  )}
                {canActivateSelectedFieldEffect && (
                  <button
                    className="btn btn-purple btn-sm"
                    disabled={busy}
                    onClick={() => {
                      if (selectedFieldCard.sourceCardId === 2) {
                        dismissTransientNotifications();
                        audioService.playSfx('cardSelect');
                        setTargetingMode('allyBoost');
                        pushTransientToast('Chọn 1 lá Nguyên tố thế Công của bạn để Oxi tăng +200 ATK.', 'info');
                      } else {
                        void sendCommand({ commandType: 'ActivateCardEffect', cardInstanceId: selectedFieldCard.instanceId }, 'statBuff');
                      }
                    }}
                  >
                    ✨ Kích hoạt hiệu ứng {selectedFieldCard.formula}
                  </button>
                )}
                <button className="btn btn-ghost btn-sm" onClick={() => inspectByCode(selectedFieldCard.cardCode)}>
                  🔍 Chi tiết <kbd>I</kbd>
                </button>
              </>
            )}

            {targetingMode !== 'none' && (
              <button
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  dismissTransientNotifications();
                  setTargetingMode('none');
                }}
              >
                Hủy chọn mục tiêu (Esc)
              </button>
            )}
          </div>
        )}

        {/* ROW 5: BOTTOM HAND & TACTICAL ACTION PAD */}
        <div className="arena-bottom-zone">
          {/* Player HUD */}
          <div
            className={`hud-player-box ${isMyTurn ? 'active-turn' : ''} ${
              myLpFx ? (myLpFx.delta < 0 ? 'lp-hit' : 'lp-heal') : ''
            } ${snapshot.viewer.lifePoints > 0 && snapshot.viewer.lifePoints <= 1000 ? 'low-lp-danger' : ''}`}
          >
            {myLpFx && (
              <span key={myLpFx.key} className={`lp-delta-popup ${myLpFx.delta < 0 ? 'damage' : 'heal'}`}>
                {myLpFx.delta > 0 ? `+${myLpFx.delta.toLocaleString('vi-VN')}` : myLpFx.delta.toLocaleString('vi-VN')} LP
              </span>
            )}
            <img
              className="hud-avatar"
              src={resolveAvatarSrc(snapshot.viewer.avatarKey, 'avatar-player')}
              alt={snapshot.viewer.displayName}
            />
            <div className="hud-info">
              <div className="hud-name-row">
                <span className="hud-name">{snapshot.viewer.displayName}</span>
                <span style={{ fontSize: 10, color: '#3cf596', fontWeight: 800 }}>BẠN</span>
              </div>
              <div className="hud-rank-row">
                <span className="hud-rank">
                  <img src="/assets/arena/icon-star.svg" alt="" width={13} height={13} />
                  {snapshot.viewer.rankTier}
                </span>
                <span className="hud-lp-text">
                  {displayMyLp.toLocaleString('vi-VN')} / {snapshot.viewer.maxLifePoints.toLocaleString('vi-VN')} LP
                </span>
              </div>
              <div className="lp-track">
                <div className="lp-fill" style={{ width: `${myLpPct}%` }} />
              </div>
            </div>
          </div>

          {/* Hand Cards + Dedicated 5-Use Challenge Card */}
          <div className="hand-zone">
            <div className="hand-tray-row">
              {snapshot.viewer.dedicatedChallengeCard && (
                <button
                  type="button"
                  className={`dedicated-challenge-card ${
                    isMyTurn &&
                    !isDiscardPendingForMe &&
                    snapshot.currentPhase === 'Action' &&
                    snapshot.viewer.challengesRemaining > 0 &&
                    snapshot.viewer.challengesUsedThisTurn === 0
                      ? 'ready'
                      : 'spent'
                  }`}
                  disabled={
                    busy ||
                    !isMyTurn ||
                    isDiscardPendingForMe ||
                    snapshot.currentPhase !== 'Action' ||
                    snapshot.viewer.challengesRemaining <= 0 ||
                    snapshot.viewer.challengesUsedThisTurn > 0
                  }
                  onMouseEnter={() => audioService.playSfx('cardHover')}
                  onClick={() =>
                    void sendCommand(
                      {
                        commandType: 'ActivateChallenge',
                        cardInstanceId: snapshot.viewer.dedicatedChallengeCard!.instanceId,
                      },
                      'challengeOpen'
                    )
                  }
                  title="Lá Thử Thách Hóa Học cố định: bấm mở ngẫu nhiên 1/100 câu hỏi THCS (20s, đúng +300 LP)"
                >
                  <span className="dcc-uses-pill">
                    {snapshot.viewer.challengesRemaining}/{snapshot.viewer.maxChallengesPerMatch} LẦN
                  </span>
                  <div className="dcc-name">Thử Thách</div>
                  <div className="dcc-art">
                    <img
                      src={snapshot.viewer.dedicatedChallengeCard.artworkPath || '/assets/cards/HC22-037.jpg'}
                      alt="Thử Thách Hóa Học"
                    />
                    <span className="dcc-symbol">100 CÂU</span>
                  </div>
                  <div className="dcc-stats">+300 LP · 20s</div>
                </button>
              )}

              <div className="hand-fan">
                {snapshot.viewer.hand.map((card, idx) => (
                  <HandMiniCard
                    key={card.instanceId}
                    card={card}
                    shortcutIndex={idx < 6 ? idx + 1 : undefined}
                    selected={selectedHandId === card.instanceId}
                    discardSuggested={isDiscardPendingForMe && snapshot.suggestedDiscardCardInstanceId === card.instanceId}
                    onClick={() => {
                      dismissTransientNotifications();
                      if (isDiscardPendingForMe) {
                        setDiscardPickId(card.instanceId);
                        return;
                      }
                      setSelectedFieldId(null);
                      setTargetingMode('none');
                      setSelectedHandId((prev) => (prev === card.instanceId ? null : card.instanceId));
                    }}
                    onInspect={() => inspectByCode(card.cardCode)}
                  />
                ))}
              </div>
            </div>
            <div className="hand-caption">
              TAY BÀI ({snapshot.viewer.handCount}/{snapshot.handLimit || 6}) · THỬ THÁCH CÒN{' '}
              {snapshot.viewer.challengesRemaining}/{snapshot.viewer.maxChallengesPerMatch} LẦN
            </div>
          </div>

          {/* 2x2 Tactical Pad — Tấn công & Kết lượt nhấn 1 lần thực thi ngay */}
          <div className="tactical-pad-wrap">
            <div className="tactical-grid">
              <button
                className="tactical-btn play"
                disabled={busy || !isMyTurn || isDiscardPendingForMe || !selectedHandCard || snapshot.currentPhase !== 'Action'}
                onClick={() => void handlePlaySelectedHand()}
              >
                <span className="tactical-btn-left">
                  <img src="/assets/arena/icon-play.svg" alt="" />
                  <span>ĐẶT BÀI</span>
                </span>
                <kbd>↵</kbd>
              </button>

              <button
                className="tactical-btn synth"
                disabled={busy || !isMyTurn || isDiscardPendingForMe || snapshot.currentPhase !== 'Action'}
                onClick={() => {
                  dismissTransientNotifications();
                  setShowSynthesis(true);
                }}
              >
                <span className="tactical-btn-left">
                  <img src="/assets/arena/icon-synth.svg" alt="" />
                  <span>TỔNG HỢP</span>
                </span>
                <kbd>S</kbd>
              </button>

              <button
                className="tactical-btn attack"
                disabled={
                  busy ||
                  !isMyTurn ||
                  isDiscardPendingForMe ||
                  snapshot.turnNumber < 2 ||
                  snapshot.currentPhase === 'ChallengePending' ||
                  snapshot.viewer.attacksUsedThisTurn >= 1
                }
                onClick={() => void handleAttackButton()}
              >
                <span className="tactical-btn-left">
                  <img src="/assets/arena/icon-attack.svg" alt="" />
                  <span>TẤN CÔNG ({snapshot.viewer.attacksUsedThisTurn}/1)</span>
                </span>
                <kbd>A</kbd>
              </button>

              <button
                className="tactical-btn endturn"
                disabled={busy || !isMyTurn || isDiscardPendingForMe || snapshot.currentPhase === 'ChallengePending'}
                onClick={handleEndTurnImmediate}
              >
                <span className="tactical-btn-left">
                  <img src="/assets/arena/icon-endturn.svg" alt="" />
                  <span>KẾT LƯỢT</span>
                </span>
                <kbd>E</kbd>
              </button>
            </div>

            <div className="tactical-limit-line">
              Nguyên tố: {snapshot.viewer.elementPlayedThisTurn ? '1/1' : '0/1'} · Tấn công:{' '}
              {snapshot.viewer.attacksUsedThisTurn}/1 · Phép/Bẫy: {snapshot.viewer.spellOrTrapPlayedThisTurn ? '1/1' : '0/1'}
            </div>

            <div className="tactical-tools-row">
              <button
                className="btn btn-ghost btn-sm"
                style={{ flex: 1 }}
                onClick={() => {
                  dismissTransientNotifications();
                  setShowLogDrawer(true);
                }}
              >
                📜 Nhật ký ({snapshot.recentLogs.length})
              </button>
              <button
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  dismissTransientNotifications();
                  setShowGuideModal(true);
                }}
                title="Xem hướng dẫn trong trận (không mất tiến trình)"
              >
                📖 Luật
              </button>
              <button
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  dismissTransientNotifications();
                  setShowShortcutsModal(true);
                }}
                title="Phím tắt chiến thuật"
              >
                ⌨
              </button>
              <button
                className="btn btn-ghost btn-sm"
                onClick={() => {
                  dismissTransientNotifications();
                  setShowSettings(true);
                }}
                title="Lưu / Tạm dừng / Âm thanh"
              >
                💾
              </button>
              <button className="btn btn-ghost btn-sm" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')} title="Về trang chủ">
                🏠
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* ROW 6: FOOTER TURN BAR */}
      <footer className="arena-footer-bar">
        <span className="footer-safety">⚠ Mô phỏng học tập THCS — Không tự thực hiện thí nghiệm hóa học.</span>
        <span className="footer-turn">
          LƯỢT {String(snapshot.turnNumber).padStart(2, '0')} ·{' '}
          {snapshot.status === 'Paused'
            ? '⏸ ĐANG TẠM DỪNG'
            : snapshot.status === 'Finished'
            ? 'TRẬN ĐẤU ĐÃ KẾT THÚC'
            : isViewerActiveTurn
            ? 'LƯỢT CỦA BẠN'
            : `LƯỢT ${snapshot.opponent.displayName.toUpperCase()}`}
        </span>
        <span className="footer-timer">
          <span style={{ color: '#c4e2fb', fontWeight: 700 }}>LƯỢT</span>
          <img src="/assets/arena/icon-clock.svg" alt="" width={17} height={17} />
          <span className={`footer-timer-val ${turnSec <= 10 ? 'urgent' : ''}`}>{turnSec}s</span>
        </span>
      </footer>

      {/* COMPACT NON-BLOCKING SLIDING COMBAT BAR (5s / TẮT NGAY KHI THAO TÁC) */}
      <CombatClashOverlay clash={activeClash} onClose={() => setActiveClash(null)} />

      {/* 6-CARD HAND LIMIT DISCARD MODAL (DISCARD PHASE) */}
      {isDiscardPendingForMe && (
        <div className="modal-backdrop">
          <div className="modal-box" style={{ maxWidth: 680, borderColor: '#ffe070' }}>
            <div className="modal-header">
              <div>
                <h3 className="section-title" style={{ color: '#ffe070' }}>
                  ✋ PHA BỎ BÀI THỪA — VƯỢT MỨC TRẦN {snapshot.handLimit} LÁ (CẦN BỎ {snapshot.excessHandCount} LÁ)
                </h3>
                <p className="muted-text">
                  {snapshot.pendingEndTurnAfterDiscard ? (
                    <>
                      Bạn vừa được phát thêm <strong>+1 lá bài cuối lượt</strong> (tay hiện có{' '}
                      <strong>{snapshot.viewer.handCount}/{snapshot.handLimit} lá</strong>). Hãy chọn 1 lá bài để bỏ
                      vào Mộ — hoặc xác nhận <strong>lá cũ nhất do hệ thống đề xuất</strong> (viền vàng) để hoàn tất
                      chuyển lượt sang đối thủ!
                    </>
                  ) : (
                    <>
                      Tay bài hiện có <strong>{snapshot.viewer.handCount}/{snapshot.handLimit} lá</strong>. Bắt buộc
                      chọn bỏ bài vào Mộ — hoặc xác nhận <strong>lá cũ nhất do hệ thống đề xuất</strong> (viền vàng) cho
                      đến khi còn <strong>{snapshot.handLimit} lá</strong> (chỉ tự động bỏ khi hết giờ lượt)!
                    </>
                  )}
                </p>
              </div>
            </div>

            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10, justifyContent: 'center', marginBottom: 16 }}>
              {snapshot.viewer.hand.map((card, idx) => (
                <div key={card.instanceId} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 4 }}>
                  <HandMiniCard
                    card={card}
                    shortcutIndex={idx < 9 ? idx + 1 : undefined}
                    selected={discardPickId === card.instanceId}
                    discardSuggested={snapshot.suggestedDiscardCardInstanceId === card.instanceId}
                    onClick={() => setDiscardPickId(card.instanceId)}
                    onInspect={() => inspectByCode(card.cardCode)}
                  />
                  {snapshot.suggestedDiscardCardInstanceId === card.instanceId && (
                    <span style={{ fontSize: 10, fontWeight: 800, color: '#ffe070' }}>Đề xuất (Cũ nhất)</span>
                  )}
                </div>
              ))}
            </div>

            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 10, flexWrap: 'wrap' }}>
              {snapshot.suggestedDiscardCardInstanceId && discardPickId !== snapshot.suggestedDiscardCardInstanceId && (
                <button
                  className="btn btn-ghost"
                  disabled={busy}
                  onClick={() => {
                    if (snapshot.suggestedDiscardCardInstanceId) {
                      setDiscardPickId(snapshot.suggestedDiscardCardInstanceId);
                    }
                  }}
                >
                  ⭐ Chọn lá cũ nhất đề xuất
                </button>
              )}
              <button
                className="btn btn-danger"
                disabled={busy || !discardPickId}
                onClick={() => {
                  if (discardPickId) {
                    void sendCommand({ commandType: 'DiscardCard', cardInstanceId: discardPickId }, 'click');
                  }
                }}
              >
                {busy
                  ? 'Đang bỏ bài...'
                  : snapshot.pendingEndTurnAfterDiscard && snapshot.excessHandCount === 1
                  ? '🗑️ Xác nhận bỏ vào Mộ & Chuyển lượt (Enter)'
                  : '🗑️ Xác nhận bỏ lá bài vào Mộ (Enter)'}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* MATERIAL-FIRST SYNTHESIS MODAL */}
      {showSynthesis && (
        <SynthesisModal
          snapshot={snapshot}
          busy={busy}
          onClose={() => setShowSynthesis(false)}
          onConfirm={async (payload) => {
            await sendCommand(
              {
                actionId: payload.actionId,
                commandType: 'SynthesizeCompound',
                recipeCardCode: payload.recipeCardCode,
                materialInstanceIds: payload.materialInstanceIds,
                balanceCardInstanceId: payload.balanceCardInstanceId,
                preferredPosition: payload.preferredPosition,
              },
              'synthesize'
            );
            setShowSynthesis(false);
          }}
        />
      )}

      <ChallengeQuestionModal
        prompt={snapshot.activeChallenge}
        outcome={snapshot.activeChallenge ? null : visibleOutcome}
        busy={busy}
        onSubmitAnswer={async (displayKey) => {
          await sendCommand({ commandType: 'AnswerChallenge', selectedOptionKey: displayKey });
        }}
        onDismissOutcome={() => {
          if (snapshot.lastChallengeOutcome) {
            setDismissedOutcomeKey(
              `${snapshot.matchId}_${snapshot.lastChallengeOutcome.questionCode}_${snapshot.viewer.challengesUsedThisMatch}`
            );
          }
        }}
      />

      <CardDetailModal card={inspectCard} onClose={() => setInspectCard(null)} />
      <InMatchGuideModal open={showGuideModal} onClose={() => setShowGuideModal(false)} />
      <ShortcutHelpModal open={showShortcutsModal} onClose={() => setShowShortcutsModal(false)} />

      <SettingsPauseModal
        open={showSettings}
        inMatch
        canPauseClock={snapshot.canPauseClock}
        isPaused={snapshot.status === 'Paused'}
        onTogglePause={async (paused) => {
          const updated = await api.setPause(snapshot.matchId, paused);
          applySnapshot(updated);
        }}
        onSaveMatch={async (name) => {
          await api.saveMatch(snapshot.matchId, name);
          pushTransientToast(`💾 Đã lưu trận đấu "${name}" thành công!`, 'info');
        }}
        onSurrender={async () => {
          await sendCommand({ commandType: 'Surrender' }, 'defeat');
        }}
        onClose={() => setShowSettings(false)}
      />

      {/* Graveyard Modal */}
      {graveModalOwner && (
        <div className="modal-backdrop" onClick={() => setGraveModalOwner(null)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="section-title">
                🪦 Mộ bài của {graveModalOwner === 'viewer' ? snapshot.viewer.displayName : snapshot.opponent.displayName}
              </h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setGraveModalOwner(null)}>
                ✕ Đóng (Esc)
              </button>
            </div>
            {(graveModalOwner === 'viewer' ? snapshot.viewer.graveyard : snapshot.opponent.graveyard).length === 0 ? (
              <p className="muted-text">Chưa có lá bài nào trong Mộ.</p>
            ) : (
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10 }}>
                {(graveModalOwner === 'viewer' ? snapshot.viewer.graveyard : snapshot.opponent.graveyard).map((c) => (
                  <HandMiniCard key={c.instanceId} card={c} selected={false} onClick={() => inspectByCode(c.cardCode)} />
                ))}
              </div>
            )}
          </div>
        </div>
      )}

      {/* Action Log Drawer */}
      {showLogDrawer && (
        <div className="modal-backdrop" onClick={() => setShowLogDrawer(false)}>
          <div className="modal-box" onClick={(e) => e.stopPropagation()}>
            <div className="modal-header">
              <h3 className="section-title">📜 NHẬT KÝ TRẬN ĐẤU</h3>
              <button className="btn btn-ghost btn-sm" onClick={() => setShowLogDrawer(false)}>
                ✕ Đóng (Esc)
              </button>
            </div>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6, maxHeight: 420, overflowY: 'auto' }}>
              {snapshot.recentLogs.map((l) => (
                <div
                  key={l.sequenceNumber}
                  style={{ fontSize: 13, padding: '7px 10px', borderRadius: 6, background: 'var(--bg-card-formula)' }}
                >
                  <strong style={{ color: 'var(--hud-turn-gold)' }}>[Lượt {l.turnNumber}]</strong> {l.summaryVi}
                </div>
              ))}
            </div>
          </div>
        </div>
      )}

      {/* THÔNG BÁO CUỐI CÙNG 5 GIÂY TRƯỚC KHI MỞ BẢNG KẾT THÚC TRẬN (CÓ ĐIỂM SỐ ĐỐI THỦ) */}
      {snapshot.status === 'Finished' && finalCountdownSec !== null && !showResultModal && (
        <div className="final-countdown-anchor" role="status" aria-live="assertive">
          <div className="final-countdown-card">
            <div style={{ fontSize: 11.5, fontWeight: 900, letterSpacing: '0.08em', color: '#ffe680' }}>
              ⚡ THÔNG BÁO CUỐI TRẬN · TỔNG KẾT SAU {finalCountdownSec} GIÂY
            </div>
            <h2
              className="section-title"
              style={{
                fontSize: 23,
                marginTop: 6,
                color:
                  snapshot.winnerPlayerId === snapshot.viewer.playerId
                    ? 'var(--cat-spell)'
                    : snapshot.winnerPlayerId === null
                    ? 'var(--hud-turn-gold)'
                    : '#ff9692',
              }}
            >
              {snapshot.winnerPlayerId === snapshot.viewer.playerId
                ? '🏆 BẠN ĐÃ GIÀNH CHIẾN THẮNG!'
                : snapshot.winnerPlayerId === null
                ? '🤝 TRẬN ĐẤU HÒA!'
                : '💔 BẠN ĐÃ THUA TRẬN NÀY!'}
            </h2>
            <p className="muted-text" style={{ marginTop: 6, fontSize: 13.5, color: '#e6f4ff' }}>
              {snapshot.endReasonVi || snapshot.endReason}
            </p>

            <div className="final-score-row">
              <div className="final-score-box">
                <div style={{ fontSize: 11, fontWeight: 800, color: '#9ee7ff' }}>
                  ĐIỂM CỦA BẠN ({snapshot.viewer.displayName})
                </div>
                <div className="final-score-lp" style={{ color: 'var(--cat-spell)' }}>
                  {snapshot.viewer.lifePoints.toLocaleString('vi-VN')} LP
                </div>
              </div>
              <div className="final-score-box opponent">
                <div style={{ fontSize: 11, fontWeight: 800, color: '#ffb6b4' }}>
                  ĐIỂM ĐỐI THỦ ({snapshot.opponent.displayName})
                </div>
                <div className="final-score-lp" style={{ color: '#ff8a86' }}>
                  {snapshot.opponent.lifePoints.toLocaleString('vi-VN')} LP
                </div>
              </div>
            </div>

            <div style={{ fontSize: 12, color: '#cde6ff' }}>
              Đang hiển thị kết quả cuối trận — mở bảng tổng kết sau{' '}
              <strong style={{ color: '#ffe680', fontFamily: 'var(--font-mono)' }}>{finalCountdownSec}s</strong>...
            </div>
            <div className="final-countdown-timer-bar" />
          </div>
        </div>
      )}

      {/* Match Result Modal (chỉ mở sau khi kết thúc 5 giây Thông báo cuối cùng) */}
      {snapshot.status === 'Finished' && showResultModal && (
        <div className="modal-backdrop">
          <div className="modal-box" style={{ maxWidth: 540, textAlign: 'center', borderColor: 'var(--hud-rank-gold)' }}>
            <h2
              className="section-title"
              style={{
                fontSize: 28,
                color:
                  snapshot.winnerPlayerId === snapshot.viewer.playerId
                    ? 'var(--cat-spell)'
                    : snapshot.winnerPlayerId === null
                    ? 'var(--hud-turn-gold)'
                    : '#ff9692',
              }}
            >
              {snapshot.winnerPlayerId === snapshot.viewer.playerId
                ? '🏆 CHIẾN THẮNG!'
                : snapshot.winnerPlayerId === null
                ? '🤝 HÒA!'
                : '💔 THẤT BẠI'}
            </h2>
            <p className="muted-text" style={{ marginTop: 8, fontSize: 14 }}>
              {snapshot.endReasonVi || snapshot.endReason}
            </p>

            <div className="stat-grid" style={{ gridTemplateColumns: '1fr 1fr', margin: '18px 0' }}>
              <div className="stat-tile">
                <div className="stat-value" style={{ color: 'var(--cat-spell)' }}>
                  {snapshot.viewer.lifePoints.toLocaleString('vi-VN')} LP
                </div>
                <div className="stat-label">Điểm của bạn · {snapshot.viewer.displayName}</div>
              </div>
              <div className="stat-tile">
                <div className="stat-value" style={{ color: '#ff9692' }}>
                  {snapshot.opponent.lifePoints.toLocaleString('vi-VN')} LP
                </div>
                <div className="stat-label">Điểm đối thủ · {snapshot.opponent.displayName}</div>
              </div>
            </div>

            <div style={{ display: 'flex', justifyContent: 'center', gap: 10, flexWrap: 'wrap' }}>
              <button className="btn btn-primary" disabled={busy} onClick={() => void handleRematch()}>
                🔁 Đấu lại (Rematch)
              </button>
              <button className="btn btn-ghost" onClick={() => setShowLogDrawer(true)}>
                📜 Xem nhật ký
              </button>
              <button className="btn btn-ghost" onClick={() => navigate('/dau-tri-the-bai-hoa-hoc')}>
                🏠 Về trang chủ
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
