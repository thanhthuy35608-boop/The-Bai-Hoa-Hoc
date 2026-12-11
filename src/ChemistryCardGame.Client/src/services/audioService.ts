import type { AudioSettingsDto } from '../types/api';

const AUDIO_STORAGE_KEY = 'hhct_nhom2_audio_settings';

export type BgmScene = 'menu' | 'battle' | 'climax' | 'challenge';

export type SfxKind =
  | 'click'
  | 'matchStart'
  | 'cardHover'
  | 'cardSelect'
  | 'cardDraw'
  | 'cardPlace'
  | 'positionChange'
  | 'trapSet'
  | 'trapTrigger'
  | 'spellCast'
  | 'acidSizzle'
  | 'electrolysisZap'
  | 'synthesize'
  | 'synthesisFail'
  | 'unlockCompound'
  | 'attack'
  | 'cardDestroy'
  | 'damage'
  | 'lpDrain'
  | 'lpHeal'
  | 'shieldProtect'
  | 'statBuff'
  | 'turnStart'
  | 'endTurn'
  | 'timerTick'
  | 'challengeOpen'
  | 'challengeCorrect'
  | 'challengeWrong'
  | 'rankUp'
  | 'victory'
  | 'defeat';

const DEFAULT_SETTINGS: AudioSettingsDto = {
  bgmEnabled: true,
  sfxEnabled: true,
  bgmVolume: 0.48,
  sfxVolume: 0.82,
  masterVolume: 1.0,
  masterMuted: false,
};

interface NoteEvent {
  freq: number;
  steps: number; // duration in 16th-note steps
  accent?: number;
}

// Bảng cao độ chuẩn (Hz) cho nhạc nền Anime Card Duel V4
const N = {
  A1: 55.0,
  Bb1: 58.27,
  C2: 65.41,
  D2: 73.42,
  E2: 82.41,
  F2: 87.31,
  G2: 98.0,
  A2: 110.0,
  Bb2: 116.54,
  B2: 123.47,
  C3: 130.81,
  Cs3: 138.59,
  D3: 146.83,
  E3: 164.81,
  F3: 174.61,
  G3: 196.0,
  A3: 220.0,
  Bb3: 233.08,
  B3: 246.94,
  C4: 261.63,
  Cs4: 277.18,
  D4: 293.66,
  E4: 329.63,
  F4: 349.23,
  Fs4: 369.99,
  G4: 392.0,
  A4: 440.0,
  Bb4: 466.16,
  B4: 493.88,
  C5: 523.25,
  Cs5: 554.37,
  D5: 587.33,
  E5: 659.25,
  F5: 698.46,
  Fs5: 739.99,
  G5: 783.99,
  A5: 880.0,
  Bb5: 932.33,
  B5: 987.77,
  C6: 1046.5,
  D6: 1174.66,
  E6: 1318.51,
  F6: 1396.91,
  G6: 1567.98,
} as const;

// 1) MENU / LOBBY (116 BPM · C Major Royal Road: Fmaj7 -> G -> Em7 -> Am7 · 64 bước)
const MENU_CHORDS: number[][] = [
  [N.F3, N.A3, N.C4, N.E4],
  [N.G3, N.B3, N.D4, N.G4],
  [N.E3, N.G3, N.B3, N.D4],
  [N.A3, N.C4, N.E4, N.G4],
];
const MENU_BASS: [number, number][] = [
  [N.F2, N.F3],
  [N.G2, N.G3],
  [N.E2, N.E3],
  [N.A2, N.A3],
];
const MENU_LEAD: Record<number, NoteEvent> = {
  0: { freq: N.C5, steps: 3, accent: 1.0 },
  3: { freq: N.E5, steps: 3, accent: 0.92 },
  6: { freq: N.G5, steps: 2, accent: 1.05 },
  8: { freq: N.A5, steps: 4, accent: 1.0 },
  12: { freq: N.G5, steps: 2, accent: 0.9 },
  14: { freq: N.E5, steps: 2, accent: 0.85 },

  16: { freq: N.D5, steps: 3, accent: 1.0 },
  19: { freq: N.G5, steps: 3, accent: 0.95 },
  22: { freq: N.F5, steps: 2, accent: 0.9 },
  24: { freq: N.E5, steps: 4, accent: 0.96 },
  28: { freq: N.D5, steps: 2, accent: 0.85 },
  30: { freq: N.C5, steps: 2, accent: 0.9 },

  32: { freq: N.B4, steps: 3, accent: 0.95 },
  35: { freq: N.D5, steps: 3, accent: 0.95 },
  38: { freq: N.G5, steps: 2, accent: 1.0 },
  40: { freq: N.E5, steps: 4, accent: 0.96 },
  44: { freq: N.D5, steps: 2, accent: 0.88 },
  46: { freq: N.B4, steps: 2, accent: 0.85 },

  48: { freq: N.C5, steps: 3, accent: 1.05 },
  51: { freq: N.E5, steps: 3, accent: 0.95 },
  54: { freq: N.A5, steps: 2, accent: 1.05 },
  56: { freq: N.G5, steps: 4, accent: 1.0 },
  60: { freq: N.E5, steps: 2, accent: 0.9 },
  62: { freq: N.D5, steps: 2, accent: 0.85 },
};

// 2) BATTLE / CLIMAX (126 BPM / 138 BPM · D Minor Anime Card Duel · 128 bước = 8 ô nhịp)
// Phrase A: Dm -> Bb -> F -> C | Phrase B: Gm -> Dm -> Bb -> A7
const BATTLE_CHORDS: number[][] = [
  [N.D3, N.F3, N.A3, N.D4],
  [N.Bb2, N.D3, N.F3, N.Bb3],
  [N.F3, N.A3, N.C4, N.F4],
  [N.C3, N.E3, N.G3, N.C4],
  [N.G3, N.Bb3, N.D4, N.G4],
  [N.D3, N.F3, N.A3, N.D4],
  [N.Bb2, N.D3, N.F3, N.Bb3],
  [N.A2, N.Cs3, N.E3, N.G3],
];
const BATTLE_BASS: [number, number][] = [
  [N.D2, N.D3],
  [N.Bb1, N.Bb2],
  [N.F2, N.F3],
  [N.C2, N.C3],
  [N.G2, N.G3],
  [N.D2, N.D3],
  [N.Bb1, N.Bb2],
  [N.A1, N.A2],
];
const BATTLE_ARPS: number[][] = [
  [N.D4, N.F4, N.A4, N.D5],
  [N.Bb3, N.D4, N.F4, N.Bb4],
  [N.C4, N.F4, N.A4, N.C5],
  [N.C4, N.E4, N.G4, N.C5],
  [N.D4, N.G4, N.Bb4, N.D5],
  [N.D4, N.F4, N.A4, N.D5],
  [N.Bb3, N.D4, N.F4, N.Bb4],
  [N.A3, N.Cs4, N.E4, N.A4],
];
const BATTLE_LEAD: Record<number, NoteEvent> = {
  // Bar 0 (Dm)
  0: { freq: N.D5, steps: 3, accent: 1.05 },
  3: { freq: N.F5, steps: 3, accent: 1.0 },
  6: { freq: N.A5, steps: 2, accent: 1.12 },
  8: { freq: N.G5, steps: 2, accent: 0.96 },
  10: { freq: N.F5, steps: 2, accent: 0.94 },
  12: { freq: N.E5, steps: 2, accent: 0.92 },
  14: { freq: N.F5, steps: 2, accent: 0.96 },

  // Bar 1 (Bb)
  16: { freq: N.F5, steps: 3, accent: 1.0 },
  19: { freq: N.D5, steps: 3, accent: 0.95 },
  22: { freq: N.Bb4, steps: 2, accent: 0.9 },
  24: { freq: N.C5, steps: 2, accent: 0.92 },
  26: { freq: N.D5, steps: 2, accent: 0.98 },
  28: { freq: N.F5, steps: 4, accent: 1.05 },

  // Bar 2 (F)
  32: { freq: N.A5, steps: 3, accent: 1.1 },
  35: { freq: N.G5, steps: 3, accent: 0.98 },
  38: { freq: N.F5, steps: 2, accent: 0.96 },
  40: { freq: N.E5, steps: 2, accent: 0.92 },
  42: { freq: N.F5, steps: 2, accent: 0.96 },
  44: { freq: N.G5, steps: 4, accent: 1.02 },

  // Bar 3 (C)
  48: { freq: N.E5, steps: 3, accent: 1.0 },
  51: { freq: N.C5, steps: 3, accent: 0.92 },
  54: { freq: N.G4, steps: 2, accent: 0.88 },
  56: { freq: N.C5, steps: 2, accent: 0.95 },
  58: { freq: N.E5, steps: 2, accent: 1.0 },
  60: { freq: N.G5, steps: 4, accent: 1.08 },

  // Bar 4 (Gm)
  64: { freq: N.G5, steps: 3, accent: 1.08 },
  67: { freq: N.Bb5, steps: 3, accent: 1.12 },
  70: { freq: N.A5, steps: 2, accent: 1.04 },
  72: { freq: N.G5, steps: 2, accent: 0.96 },
  74: { freq: N.F5, steps: 2, accent: 0.94 },
  76: { freq: N.G5, steps: 4, accent: 1.04 },

  // Bar 5 (Dm — heroic peak!)
  80: { freq: N.A5, steps: 3, accent: 1.1 },
  83: { freq: N.F5, steps: 3, accent: 0.98 },
  86: { freq: N.D5, steps: 2, accent: 0.96 },
  88: { freq: N.F5, steps: 2, accent: 1.0 },
  90: { freq: N.A5, steps: 2, accent: 1.08 },
  92: { freq: N.D6, steps: 4, accent: 1.15 },

  // Bar 6 (Bb)
  96: { freq: N.Bb5, steps: 3, accent: 1.08 },
  99: { freq: N.A5, steps: 3, accent: 1.0 },
  102: { freq: N.G5, steps: 2, accent: 0.96 },
  104: { freq: N.F5, steps: 2, accent: 0.95 },
  106: { freq: N.E5, steps: 2, accent: 0.92 },
  108: { freq: N.D5, steps: 4, accent: 0.98 },

  // Bar 7 (A7 — dramatic turnaround back to Dm!)
  112: { freq: N.E5, steps: 3, accent: 1.04 },
  115: { freq: N.Cs5, steps: 3, accent: 1.0 },
  118: { freq: N.E5, steps: 2, accent: 1.04 },
  120: { freq: N.A5, steps: 3, accent: 1.12 },
  123: { freq: N.G5, steps: 3, accent: 1.02 },
  126: { freq: N.E5, steps: 2, accent: 0.96 },
};

// 3) CHALLENGE QUIZ (122 BPM · Game-show marimba & groove: C -> G -> Am -> F · 64 bước)
const QUIZ_ARPS: number[][] = [
  [N.C4, N.E4, N.G4, N.C5],
  [N.G3, N.B3, N.D4, N.G4],
  [N.A3, N.C4, N.E4, N.A4],
  [N.F3, N.A3, N.C4, N.F4],
];
const QUIZ_BASS: [number, number][] = [
  [N.C2, N.G2],
  [N.G2, N.D3],
  [N.A2, N.E3],
  [N.F2, N.C3],
];

/**
 * AudioService V4 — Động cơ âm thanh Anime Card Duel đa lớp (Web Audio API):
 * - Look-ahead Sequencer chính xác từng nhịp (25ms tick, 110ms lookahead), không bị giật nhịp.
 * - 04 cảnh nhạc nền thích ứng: Sảnh tươi sáng (116 BPM), Đấu trí Anime Duel (126 BPM),
 *   Kịch tính LP thấp (138 BPM) và Thử Thách 20s (122 BPM) với đủ Trống, Bass, Hợp âm, Arpeggio & Lead.
 * - Master DynamicsCompressorNode giúp âm thanh dày, trong, giàu lực mà tuyệt đối không vỡ tiếng.
 * - Hiệu ứng SFX nhiều tầng (ra bài, rút bù liên tiếp, giao chiến, bẫy kích hoạt, phản ứng hóa học, mở khóa).
 */
class AudioService {
  private ctx: AudioContext | null = null;
  private masterCompressor: DynamicsCompressorNode | null = null;
  private bgmGain: GainNode | null = null;
  private sfxGain: GainNode | null = null;
  private noiseBuffer: AudioBuffer | null = null;

  private schedulerTimer: number | null = null;
  private nextStepTime = 0;
  private currentStep = 0;
  private scene: BgmScene = 'menu';

  private lastPlayedAt = new Map<string, number>();
  private settings: AudioSettingsDto = this.loadLocal();

  private loadLocal(): AudioSettingsDto {
    try {
      const raw = localStorage.getItem(AUDIO_STORAGE_KEY);
      if (!raw) return { ...DEFAULT_SETTINGS };
      const parsed = JSON.parse(raw) as Partial<AudioSettingsDto>;
      return {
        bgmEnabled: parsed.bgmEnabled ?? DEFAULT_SETTINGS.bgmEnabled,
        sfxEnabled: parsed.sfxEnabled ?? DEFAULT_SETTINGS.sfxEnabled,
        bgmVolume: Math.min(1, Math.max(0, parsed.bgmVolume ?? DEFAULT_SETTINGS.bgmVolume)),
        sfxVolume: Math.min(1, Math.max(0, parsed.sfxVolume ?? DEFAULT_SETTINGS.sfxVolume)),
        masterVolume: Math.min(1, Math.max(0, parsed.masterVolume ?? DEFAULT_SETTINGS.masterVolume)),
        masterMuted: parsed.masterMuted ?? DEFAULT_SETTINGS.masterMuted,
      };
    } catch {
      return { ...DEFAULT_SETTINGS };
    }
  }

  getSettings(): AudioSettingsDto {
    return { ...this.settings };
  }

  getBgmScene(): BgmScene {
    return this.scene;
  }

  private getEffectiveBgmGain(): number {
    if (this.settings.masterMuted || !this.settings.bgmEnabled) return 0;
    return this.settings.masterVolume * this.settings.bgmVolume * 0.36;
  }

  private getEffectiveSfxGain(): number {
    if (this.settings.masterMuted || !this.settings.sfxEnabled) return 0;
    return this.settings.masterVolume * this.settings.sfxVolume * 0.44;
  }

  toggleMasterMute(): AudioSettingsDto {
    const next = { ...this.settings, masterMuted: !this.settings.masterMuted };
    this.applySettings(next);
    return next;
  }

  applySettings(next: Partial<AudioSettingsDto>): void {
    this.settings = {
      bgmEnabled: next.bgmEnabled ?? this.settings.bgmEnabled,
      sfxEnabled: next.sfxEnabled ?? this.settings.sfxEnabled,
      bgmVolume: Math.min(1, Math.max(0, next.bgmVolume ?? this.settings.bgmVolume)),
      sfxVolume: Math.min(1, Math.max(0, next.sfxVolume ?? this.settings.sfxVolume)),
      masterVolume: Math.min(1, Math.max(0, next.masterVolume ?? this.settings.masterVolume)),
      masterMuted: next.masterMuted ?? this.settings.masterMuted,
    };
    localStorage.setItem(AUDIO_STORAGE_KEY, JSON.stringify(this.settings));

    if (this.ctx && this.bgmGain) {
      this.bgmGain.gain.setTargetAtTime(this.getEffectiveBgmGain(), this.ctx.currentTime, 0.06);
    }
    if (this.ctx && this.sfxGain) {
      this.sfxGain.gain.setTargetAtTime(1.0, this.ctx.currentTime, 0.04);
    }

    if (this.settings.bgmEnabled && !this.settings.masterMuted) {
      if (this.ctx) {
        this.ensureBgmLoop();
      }
    } else {
      this.stopBgmLoop();
    }
  }

  setBgmScene(nextScene: BgmScene): void {
    if (this.scene === nextScene) return;
    this.scene = nextScene;
    // Giữ nhịp tự nhiên khi chuyển giữa battle <-> climax; reset về đầu ô nhịp khi đổi sang menu/challenge
    if (nextScene === 'menu' || nextScene === 'challenge') {
      this.currentStep = 0;
    } else {
      this.currentStep = this.currentStep % 128;
    }
    if (this.ctx && this.settings.bgmEnabled && !this.settings.masterMuted) {
      this.ensureBgmLoop();
    }
  }

  private ensureContext(): AudioContext | null {
    if (typeof window === 'undefined') return null;
    if (!this.ctx) {
      const AudioCtx =
        window.AudioContext ||
        (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return null;
      this.ctx = new AudioCtx();

      // Master DynamicsCompressor ngăn vỡ tiếng khi nhiều lớp nhạc & SFX vang cùng lúc
      this.masterCompressor = this.ctx.createDynamicsCompressor();
      this.masterCompressor.threshold.value = -14;
      this.masterCompressor.knee.value = 18;
      this.masterCompressor.ratio.value = 4.5;
      this.masterCompressor.attack.value = 0.004;
      this.masterCompressor.release.value = 0.14;
      this.masterCompressor.connect(this.ctx.destination);

      this.bgmGain = this.ctx.createGain();
      this.bgmGain.gain.value = this.getEffectiveBgmGain();
      this.bgmGain.connect(this.masterCompressor);

      this.sfxGain = this.ctx.createGain();
      this.sfxGain.gain.value = 1.0;
      this.sfxGain.connect(this.masterCompressor);

      this.noiseBuffer = this.createNoiseBuffer(this.ctx, 1.2);
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
    return this.ctx;
  }

  private createNoiseBuffer(ctx: AudioContext, durationSec: number): AudioBuffer {
    const length = Math.floor(ctx.sampleRate * durationSec);
    const buffer = ctx.createBuffer(1, length, ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < length; i++) {
      data[i] = Math.random() * 2 - 1;
    }
    return buffer;
  }

  startBgmOnInteraction(): void {
    const ctx = this.ensureContext();
    if (!ctx) return;
    if (this.bgmGain) {
      this.bgmGain.gain.setTargetAtTime(this.getEffectiveBgmGain(), ctx.currentTime, 0.06);
    }
    if (!this.settings.bgmEnabled || this.settings.masterMuted) return;
    this.ensureBgmLoop();
  }

  private getStepDurationSec(): number {
    const bpm =
      this.scene === 'climax' ? 138 : this.scene === 'battle' ? 126 : this.scene === 'challenge' ? 122 : 116;
    return 60 / bpm / 4; // 16th note
  }

  private ensureBgmLoop(): void {
    if (this.schedulerTimer !== null || !this.settings.bgmEnabled || this.settings.masterMuted) return;
    const ctx = this.ctx;
    if (!ctx) return;

    this.nextStepTime = ctx.currentTime + 0.05;
    this.schedulerTimer = window.setInterval(() => {
      if (!this.ctx || !this.bgmGain || this.getEffectiveBgmGain() <= 0) return;
      if (this.ctx.state !== 'running') return;

      // Bảo vệ nếu trình duyệt vừa ẩn tab lâu -> không bắn dồn nhiều bước
      if (this.nextStepTime < this.ctx.currentTime - 0.25) {
        this.nextStepTime = this.ctx.currentTime + 0.04;
      }

      const lookaheadSec = 0.12;
      while (this.nextStepTime < this.ctx.currentTime + lookaheadSec) {
        this.scheduleBgmStep(this.ctx, this.bgmGain, this.currentStep, this.nextStepTime);
        this.nextStepTime += this.getStepDurationSec();
        this.currentStep = (this.currentStep + 1) % 128;
      }
    }, 25);
  }

  private stopBgmLoop(): void {
    if (this.schedulerTimer !== null) {
      window.clearInterval(this.schedulerTimer);
      this.schedulerTimer = null;
    }
  }

  private scheduleBgmStep(ctx: AudioContext, dest: AudioNode, rawStep: number, time: number): void {
    const stepDur = this.getStepDurationSec();
    if (this.scene === 'menu') {
      this.scheduleMenuStep(ctx, dest, rawStep % 64, time, stepDur);
    } else if (this.scene === 'challenge') {
      this.scheduleQuizStep(ctx, dest, rawStep % 64, time, stepDur);
    } else {
      this.scheduleBattleStep(ctx, dest, rawStep % 128, time, stepDur, this.scene === 'climax');
    }
  }

  private scheduleMenuStep(ctx: AudioContext, dest: AudioNode, step: number, time: number, stepDur: number): void {
    const bar = Math.floor(step / 16);
    const beatStep = step % 16;
    const chord = MENU_CHORDS[bar];
    const [bassLow, bassHigh] = MENU_BASS[bar];

    // 1. Warm electric pad chord on bar start + gentle syncopated stab on step 10
    if (beatStep === 0 || beatStep === 10) {
      const dur = beatStep === 0 ? stepDur * 9 : stepDur * 5;
      for (const f of chord) {
        this.schedOsc(ctx, dest, {
          freq: f,
          time,
          dur,
          type: 'triangle',
          gain: beatStep === 0 ? 0.095 : 0.06,
          attack: 0.03,
          lowpass: 1450,
        });
      }
    }

    // 2. Bouncy synth bass
    if (beatStep === 0 || beatStep === 6 || beatStep === 8 || beatStep === 14) {
      const f = beatStep === 6 || beatStep === 14 ? bassHigh : bassLow;
      this.schedOsc(ctx, dest, {
        freq: f,
        time,
        dur: stepDur * 1.9,
        type: 'triangle',
        gain: 0.24,
        attack: 0.008,
        lowpass: 620,
      });
    }

    // 3. Crystalline lab arpeggio sparkle
    if (step % 2 === 0) {
      const arpNote = chord[(step / 2) % chord.length] * 2;
      this.schedOsc(ctx, dest, {
        freq: arpNote,
        time,
        dur: stepDur * 1.35,
        type: 'sine',
        gain: 0.065,
        attack: 0.005,
        lowpass: 3200,
      });
    }

    // 4. Cheerful lead pluck melody
    const lead = MENU_LEAD[step];
    if (lead) {
      this.schedLeadVoice(ctx, dest, lead.freq, time, stepDur * lead.steps * 0.92, 0.145 * (lead.accent ?? 1), false);
    }

    // 5. Light modern groove (soft kick + crisp shaker hat)
    if (beatStep === 0 || beatStep === 8) {
      this.schedKick(ctx, dest, time, 0.22);
    }
    if (beatStep === 4 || beatStep === 12) {
      this.schedRim(ctx, dest, time, 0.09);
    }
    if (beatStep % 2 === 1) {
      this.schedHat(ctx, dest, time, beatStep % 4 === 2 ? 0.06 : 0.035, false);
    }
  }

  private scheduleBattleStep(
    ctx: AudioContext,
    dest: AudioNode,
    step: number,
    time: number,
    stepDur: number,
    climax: boolean
  ): void {
    const bar = Math.floor(step / 16);
    const beatStep = step % 16;
    const chord = BATTLE_CHORDS[bar];
    const [bassLow, bassHigh] = BATTLE_BASS[bar];
    const arp = BATTLE_ARPS[bar];

    // 1. Punchy Anime Duel Drums
    const isKick =
      beatStep === 0 ||
      beatStep === 6 ||
      beatStep === 8 ||
      (climax ? beatStep === 10 || beatStep === 14 : beatStep === 10 && bar % 2 === 1);
    if (isKick) {
      this.schedKick(ctx, dest, time, climax ? 0.42 : 0.34);
    }

    const isSnare = beatStep === 4 || beatStep === 12 || (bar === 7 && (beatStep === 14 || beatStep === 15));
    if (isSnare) {
      this.schedSnare(ctx, dest, time, climax ? 0.24 : 0.19);
    }

    // Driving hi-hat pattern (16th-note pulse in climax, energetic 8th+syncopation in battle)
    if (climax || beatStep % 2 === 0 || beatStep === 7 || beatStep === 15) {
      const openHat = beatStep === 2 || beatStep === 10;
      this.schedHat(ctx, dest, time, openHat ? 0.09 : 0.048, openHat);
    }

    // 2. Driving 8th-note Anime Octave Bass
    if (beatStep % 2 === 0) {
      const isOctaveUp = beatStep % 4 === 2;
      const bassFreq = isOctaveUp ? bassHigh : bassLow;
      this.schedOsc(ctx, dest, {
        freq: bassFreq,
        time,
        dur: stepDur * 1.75,
        type: 'sawtooth',
        gain: climax ? 0.2 : 0.165,
        attack: 0.006,
        lowpass: climax ? 980 : 760,
      });
      // Sub layer for warmth & punch
      this.schedOsc(ctx, dest, {
        freq: bassLow,
        time,
        dur: stepDur * 1.8,
        type: 'sine',
        gain: 0.22,
        attack: 0.005,
      });
    }

    // 3. Harmonic Synth Brass/Pad Stabs
    if (beatStep === 0 || (climax && beatStep === 8)) {
      const dur = climax ? stepDur * 6 : stepDur * 10;
      for (const f of chord) {
        this.schedOsc(ctx, dest, {
          freq: f,
          time,
          dur,
          type: 'sawtooth',
          gain: climax ? 0.055 : 0.045,
          attack: 0.018,
          lowpass: climax ? 1900 : 1350,
        });
      }
    }

    // 4. Sparkling 16th-note Tactical Arpeggio
    const arpIdx = (step + (bar % 2 === 1 ? 1 : 0)) % arp.length;
    const arpFreq = climax && step % 4 === 3 ? arp[arpIdx] * 2 : arp[arpIdx];
    this.schedOsc(ctx, dest, {
      freq: arpFreq,
      time,
      dur: stepDur * 0.9,
      type: 'triangle',
      gain: climax ? 0.088 : 0.068,
      attack: 0.004,
      lowpass: climax ? 3600 : 2500,
    });

    // 5. Heroic Dual-Detuned Anime Lead Melody
    const lead = BATTLE_LEAD[step];
    if (lead) {
      const dur = stepDur * lead.steps * 0.94;
      const gain = (climax ? 0.175 : 0.15) * (lead.accent ?? 1);
      this.schedLeadVoice(ctx, dest, lead.freq, time, dur, gain, true);
      if (climax && lead.steps >= 3) {
        // Shimmering upper harmonic accent in climax mode
        this.schedOsc(ctx, dest, {
          freq: lead.freq * 2,
          time,
          dur: dur * 0.7,
          type: 'sine',
          gain: 0.04,
          attack: 0.01,
        });
      }
    }
  }

  private scheduleQuizStep(ctx: AudioContext, dest: AudioNode, step: number, time: number, stepDur: number): void {
    const bar = Math.floor(step / 16);
    const beatStep = step % 16;
    const arp = QUIZ_ARPS[bar];
    const [b1, b2] = QUIZ_BASS[bar];

    // Game-show ticking clock groove
    if (beatStep % 4 === 0) {
      this.schedKick(ctx, dest, time, 0.24);
    }
    if (beatStep % 4 === 2) {
      this.schedRim(ctx, dest, time, 0.12);
    }
    this.schedHat(ctx, dest, time, beatStep % 2 === 0 ? 0.055 : 0.028, false);

    // Bouncy staccato bass
    if (beatStep === 0 || beatStep === 4 || beatStep === 8 || beatStep === 12) {
      this.schedOsc(ctx, dest, {
        freq: beatStep === 4 || beatStep === 12 ? b2 : b1,
        time,
        dur: stepDur * 1.6,
        type: 'triangle',
        gain: 0.22,
        attack: 0.006,
        lowpass: 720,
      });
    }

    // Playful marimba/bell chord arpeggio
    if (beatStep % 2 === 0) {
      const freq = arp[(beatStep / 2) % arp.length] * 2;
      this.schedOsc(ctx, dest, {
        freq,
        time,
        dur: stepDur * 1.2,
        type: 'sine',
        gain: 0.11,
        attack: 0.004,
      });
    }
  }

  private schedLeadVoice(
    ctx: AudioContext,
    dest: AudioNode,
    freq: number,
    time: number,
    dur: number,
    gain: number,
    heroicSaw: boolean
  ): void {
    const filter = ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(heroicSaw ? 3400 : 2800, time);
    filter.frequency.exponentialRampToValueAtTime(heroicSaw ? 1450 : 1200, time + dur);
    filter.Q.value = heroicSaw ? 1.8 : 1.0;

    const env = ctx.createGain();
    env.gain.setValueAtTime(0.0008, time);
    env.gain.linearRampToValueAtTime(gain, time + 0.012);
    env.gain.exponentialRampToValueAtTime(Math.max(0.001, gain * 0.55), time + dur * 0.65);
    env.gain.exponentialRampToValueAtTime(0.0008, time + dur);

    const osc1 = ctx.createOscillator();
    const osc2 = ctx.createOscillator();
    osc1.type = heroicSaw ? 'sawtooth' : 'triangle';
    osc2.type = 'triangle';
    osc1.frequency.setValueAtTime(freq, time);
    osc2.frequency.setValueAtTime(freq, time);
    osc1.detune.setValueAtTime(-5, time);
    osc2.detune.setValueAtTime(5, time);

    osc1.connect(filter);
    osc2.connect(filter);
    filter.connect(env);
    env.connect(dest);

    osc1.start(time);
    osc2.start(time);
    osc1.stop(time + dur + 0.02);
    osc2.stop(time + dur + 0.02);
  }

  private schedOsc(
    ctx: AudioContext,
    dest: AudioNode,
    opts: {
      freq: number;
      time: number;
      dur: number;
      type: OscillatorType;
      gain: number;
      attack?: number;
      lowpass?: number;
    }
  ): void {
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = opts.type;
    osc.frequency.setValueAtTime(Math.max(20, opts.freq), opts.time);

    const atk = Math.min(opts.attack ?? 0.01, opts.dur * 0.45);
    env.gain.setValueAtTime(0.0008, opts.time);
    env.gain.linearRampToValueAtTime(Math.max(0.0015, opts.gain), opts.time + atk);
    env.gain.exponentialRampToValueAtTime(0.0008, opts.time + opts.dur);

    if (opts.lowpass) {
      const filter = ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.setValueAtTime(opts.lowpass, opts.time);
      osc.connect(filter);
      filter.connect(env);
    } else {
      osc.connect(env);
    }
    env.connect(dest);
    osc.start(opts.time);
    osc.stop(opts.time + opts.dur + 0.02);
  }

  private schedKick(ctx: AudioContext, dest: AudioNode, time: number, gain: number): void {
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(142, time);
    osc.frequency.exponentialRampToValueAtTime(44, time + 0.11);

    env.gain.setValueAtTime(gain, time);
    env.gain.exponentialRampToValueAtTime(0.001, time + 0.15);

    osc.connect(env);
    env.connect(dest);
    osc.start(time);
    osc.stop(time + 0.16);
  }

  private schedSnare(ctx: AudioContext, dest: AudioNode, time: number, gain: number): void {
    if (this.noiseBuffer) {
      const src = ctx.createBufferSource();
      src.buffer = this.noiseBuffer;
      const bp = ctx.createBiquadFilter();
      bp.type = 'bandpass';
      bp.frequency.setValueAtTime(2100, time);
      bp.Q.value = 1.2;
      const env = ctx.createGain();
      env.gain.setValueAtTime(gain, time);
      env.gain.exponentialRampToValueAtTime(0.001, time + 0.12);
      src.connect(bp);
      bp.connect(env);
      env.connect(dest);
      src.start(time);
      src.stop(time + 0.13);
    }

    const body = ctx.createOscillator();
    const bEnv = ctx.createGain();
    body.type = 'triangle';
    body.frequency.setValueAtTime(215, time);
    body.frequency.exponentialRampToValueAtTime(115, time + 0.065);
    bEnv.gain.setValueAtTime(gain * 0.72, time);
    bEnv.gain.exponentialRampToValueAtTime(0.001, time + 0.08);
    body.connect(bEnv);
    bEnv.connect(dest);
    body.start(time);
    body.stop(time + 0.09);
  }

  private schedHat(ctx: AudioContext, dest: AudioNode, time: number, gain: number, open: boolean): void {
    if (!this.noiseBuffer) return;
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const hp = ctx.createBiquadFilter();
    hp.type = 'highpass';
    hp.frequency.setValueAtTime(7200, time);
    const env = ctx.createGain();
    const dur = open ? 0.11 : 0.036;
    env.gain.setValueAtTime(gain, time);
    env.gain.exponentialRampToValueAtTime(0.0008, time + dur);
    src.connect(hp);
    hp.connect(env);
    env.connect(dest);
    src.start(time);
    src.stop(time + dur + 0.01);
  }

  private schedRim(ctx: AudioContext, dest: AudioNode, time: number, gain: number): void {
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = 'triangle';
    osc.frequency.setValueAtTime(980, time);
    osc.frequency.exponentialRampToValueAtTime(420, time + 0.028);
    env.gain.setValueAtTime(gain, time);
    env.gain.exponentialRampToValueAtTime(0.0008, time + 0.035);
    osc.connect(env);
    env.connect(dest);
    osc.start(time);
    osc.stop(time + 0.04);
  }

  private duckBgm(durationSec = 1.0): void {
    if (!this.ctx || !this.bgmGain || this.getEffectiveBgmGain() <= 0) return;
    const now = this.ctx.currentTime;
    const normal = this.getEffectiveBgmGain();
    this.bgmGain.gain.cancelScheduledValues(now);
    this.bgmGain.gain.setTargetAtTime(normal * 0.32, now, 0.04);
    this.bgmGain.gain.setTargetAtTime(normal, now + durationSec, 0.25);
  }

  private isThrottled(key: string, minGapMs: number): boolean {
    const now = performance.now();
    const prev = this.lastPlayedAt.get(key) ?? 0;
    if (now - prev < minGapMs) return true;
    this.lastPlayedAt.set(key, now);
    return false;
  }

  private getSfxDest(ctx: AudioContext): AudioNode {
    return this.sfxGain ?? this.masterCompressor ?? ctx.destination;
  }

  private playTone(
    ctx: AudioContext,
    opts: {
      freq: number;
      endFreq?: number;
      dur: number;
      delay?: number;
      type?: OscillatorType;
      gain?: number;
      attack?: number;
      lowpass?: number;
      detune?: number;
    }
  ): void {
    const start = ctx.currentTime + (opts.delay ?? 0);
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = opts.type ?? 'triangle';
    osc.frequency.setValueAtTime(Math.max(20, opts.freq), start);
    if (opts.detune) {
      osc.detune.setValueAtTime(opts.detune, start);
    }
    if (opts.endFreq && opts.endFreq !== opts.freq) {
      osc.frequency.exponentialRampToValueAtTime(Math.max(20, opts.endFreq), start + opts.dur);
    }

    const peak = Math.max(0.002, opts.gain ?? 0.2);
    const attack = Math.min(opts.attack ?? 0.009, opts.dur * 0.45);
    env.gain.setValueAtTime(0.0008, start);
    env.gain.linearRampToValueAtTime(peak, start + attack);
    env.gain.exponentialRampToValueAtTime(0.0008, start + opts.dur);

    const dest = this.getSfxDest(ctx);
    if (opts.lowpass) {
      const filter = ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = opts.lowpass;
      osc.connect(filter);
      filter.connect(env);
    } else {
      osc.connect(env);
    }

    env.connect(dest);
    osc.start(start);
    osc.stop(start + opts.dur + 0.025);
  }

  private playNoise(
    ctx: AudioContext,
    opts: {
      dur: number;
      delay?: number;
      gain?: number;
      filterType?: BiquadFilterType;
      freq: number;
      endFreq?: number;
      q?: number;
    }
  ): void {
    if (!this.noiseBuffer) return;
    const start = ctx.currentTime + (opts.delay ?? 0);
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;

    const filter = ctx.createBiquadFilter();
    filter.type = opts.filterType ?? 'bandpass';
    filter.frequency.setValueAtTime(opts.freq, start);
    if (opts.endFreq && opts.endFreq !== opts.freq) {
      filter.frequency.exponentialRampToValueAtTime(Math.max(60, opts.endFreq), start + opts.dur);
    }
    filter.Q.value = opts.q ?? 1.8;

    const env = ctx.createGain();
    const peak = Math.max(0.002, opts.gain ?? 0.16);
    env.gain.setValueAtTime(0.0008, start);
    env.gain.linearRampToValueAtTime(peak, start + 0.01);
    env.gain.exponentialRampToValueAtTime(0.0008, start + opts.dur);

    src.connect(filter);
    filter.connect(env);
    env.connect(this.getSfxDest(ctx));
    src.start(start);
    src.stop(start + opts.dur + 0.025);
  }

  /**
   * Hiệu ứng rút bù liên tiếp (1–3 thẻ) khi hệ thống tự động nạp đủ 5 lá bài trên tay.
   */
  playCardRefill(count = 1): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0 || this.isThrottled('cardRefill', 90)) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    const cards = Math.min(4, Math.max(1, count));
    for (let i = 0; i < cards; i++) {
      const d = i * 0.075;
      this.playNoise(ctx, { dur: 0.09, delay: d, freq: 1400 + i * 240, endFreq: 3400, q: 1.5, gain: v * 0.45 });
      this.playTone(ctx, {
        freq: 523.25 * Math.pow(1.122, i),
        endFreq: 783.99 * Math.pow(1.122, i),
        dur: 0.08,
        delay: d + 0.02,
        type: 'triangle',
        gain: v * 0.36,
      });
    }
  }

  playLpDrain(damageAmount = 500): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0 || this.isThrottled('lpDrain', 140)) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    const ticks = Math.min(20, Math.max(8, Math.round(damageAmount / 70)));
    const interval = 0.024;
    // Sub punch at start of LP drop
    this.playTone(ctx, { freq: 220, endFreq: 62, dur: 0.14, type: 'sawtooth', gain: v * 0.72, lowpass: 880 });

    // Classic anime duel LP counter roll
    for (let i = 0; i < ticks; i++) {
      const progress = i / Math.max(1, ticks - 1);
      const tickFreq = 1880 - progress * 720;
      this.playTone(ctx, {
        freq: tickFreq,
        endFreq: tickFreq * 0.9,
        dur: 0.02,
        delay: 0.035 + i * interval,
        type: 'square',
        gain: v * (0.34 - progress * 0.08),
        attack: 0.002,
        lowpass: 2900,
      });
    }

    const endDelay = 0.045 + ticks * interval;
    this.playTone(ctx, { freq: 720, endFreq: 440, dur: 0.16, delay: endDelay, type: 'triangle', gain: v * 0.65 });
  }

  playAttackClash(damageToDefender = 500, damageToAttacker = 0, destroyed = false): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0 || this.isThrottled('attackClash', 180)) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    this.duckBgm(0.65);

    // 1. Anime slash / energy dash
    this.playNoise(ctx, { dur: 0.17, filterType: 'bandpass', freq: 620, endFreq: 3800, q: 1.5, gain: v * 0.78 });
    this.playTone(ctx, { freq: 260, endFreq: 880, dur: 0.13, type: 'sawtooth', gain: v * 0.52, lowpass: 2400 });

    // 2. Seismic impact + metallic ring
    this.playTone(ctx, { freq: 175, endFreq: 36, dur: 0.28, delay: 0.12, type: 'sine', gain: v * 1.25 });
    this.playTone(ctx, { freq: 420, endFreq: 92, dur: 0.2, delay: 0.12, type: 'sawtooth', gain: v * 0.8, lowpass: 1700 });
    this.playNoise(ctx, { dur: 0.18, delay: 0.12, filterType: 'lowpass', freq: 2900, endFreq: 240, gain: v * 0.88 });
    this.playTone(ctx, { freq: 1680, endFreq: 1020, dur: 0.14, delay: 0.13, type: 'triangle', gain: v * 0.5 });
    this.playTone(ctx, { freq: 2350, endFreq: 1580, dur: 0.11, delay: 0.13, type: 'sine', gain: v * 0.34 });

    if (destroyed) {
      window.setTimeout(() => this.playSfx('cardDestroy'), 230);
    }

    const maxDmg = Math.max(damageToDefender, damageToAttacker);
    if (maxDmg > 0) {
      window.setTimeout(() => this.playLpDrain(maxDmg), 295);
    }
  }

  playSfx(kind: SfxKind): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0) return;

    const gap = kind === 'cardHover' ? 80 : kind === 'timerTick' ? 240 : 40;
    if (this.isThrottled(kind, gap)) return;

    const ctx = this.ensureContext();
    if (!ctx) return;

    switch (kind) {
      case 'click':
        this.playTone(ctx, { freq: 740, endFreq: 980, dur: 0.048, type: 'triangle', gain: v * 0.44 });
        this.playTone(ctx, { freq: 1480, dur: 0.032, delay: 0.012, type: 'sine', gain: v * 0.22 });
        break;

      case 'matchStart':
        // Heroic anime duel start fanfare!
        this.duckBgm(1.1);
        this.playTone(ctx, { freq: 146.83, dur: 0.45, type: 'sawtooth', gain: v * 0.5, lowpass: 900 });
        [N.D4, N.A4, N.D5, N.F5, N.A5].forEach((f, idx) => {
          this.playTone(ctx, {
            freq: f,
            dur: idx === 4 ? 0.42 : 0.18,
            delay: idx * 0.068,
            type: idx % 2 === 0 ? 'sawtooth' : 'triangle',
            gain: v * (idx === 4 ? 0.78 : 0.62),
            lowpass: 3200,
          });
        });
        this.playNoise(ctx, { dur: 0.22, delay: 0.24, filterType: 'bandpass', freq: 1600, endFreq: 4200, q: 1.6, gain: v * 0.36 });
        break;

      case 'cardHover':
        this.playNoise(ctx, { dur: 0.036, freq: 2900, endFreq: 1850, q: 2.3, gain: v * 0.24 });
        break;

      case 'cardSelect':
        this.playNoise(ctx, { dur: 0.045, freq: 2400, endFreq: 3500, q: 2.0, gain: v * 0.3 });
        this.playTone(ctx, { freq: 587.33, endFreq: 880, dur: 0.062, type: 'triangle', gain: v * 0.42 });
        this.playTone(ctx, { freq: 1174.66, dur: 0.055, delay: 0.025, type: 'sine', gain: v * 0.26 });
        break;

      case 'cardDraw':
        this.playCardRefill(1);
        break;

      case 'cardPlace':
        // Punchy anime card slam + glowing summon ping
        this.playNoise(ctx, { dur: 0.075, freq: 1700, endFreq: 450, q: 1.3, gain: v * 0.64 });
        this.playTone(ctx, { freq: 180, endFreq: 48, dur: 0.14, type: 'sine', gain: v * 1.05 });
        this.playTone(ctx, { freq: 587.33, endFreq: 880, dur: 0.14, delay: 0.03, type: 'triangle', gain: v * 0.52 });
        this.playTone(ctx, { freq: 1174.66, dur: 0.16, delay: 0.055, type: 'sine', gain: v * 0.34 });
        break;

      case 'positionChange':
        this.playNoise(ctx, { dur: 0.08, freq: 2000, endFreq: 920, q: 2.0, gain: v * 0.45 });
        this.playTone(ctx, { freq: 440, endFreq: 659.25, dur: 0.075, delay: 0.015, type: 'triangle', gain: v * 0.52 });
        this.playTone(ctx, { freq: 880, dur: 0.06, delay: 0.075, type: 'sine', gain: v * 0.42 });
        break;

      case 'trapSet':
        this.playNoise(ctx, { dur: 0.095, freq: 1400, endFreq: 420, q: 2.1, gain: v * 0.46 });
        this.playTone(ctx, { freq: 392, endFreq: 196, dur: 0.15, type: 'triangle', gain: v * 0.6 });
        this.playTone(ctx, { freq: 293.66, endFreq: 146.83, dur: 0.16, delay: 0.04, type: 'sine', gain: v * 0.45 });
        break;

      case 'trapTrigger':
        // Dramatic anime "BẪY KÍCH HOẠT!" brass stab + sub boom
        this.duckBgm(0.8);
        this.playTone(ctx, { freq: 155, endFreq: 48, dur: 0.28, type: 'sine', gain: v * 1.1 });
        this.playTone(ctx, { freq: 932.33, endFreq: 698.46, dur: 0.15, type: 'sawtooth', gain: v * 0.72, lowpass: 2600 });
        this.playTone(ctx, { freq: 1396.91, endFreq: 880, dur: 0.24, delay: 0.085, type: 'sawtooth', gain: v * 0.78, lowpass: 3000 });
        this.playTone(ctx, { freq: 1396.91, endFreq: 880, dur: 0.24, delay: 0.085, type: 'sawtooth', detune: 8, gain: v * 0.52, lowpass: 3000 });
        break;

      case 'spellCast':
        // Magical shimmering lab spell wave
        this.playNoise(ctx, { dur: 0.18, freq: 2400, endFreq: 5200, q: 2.2, gain: v * 0.34 });
        [N.C5, N.E5, N.G5, N.B5, N.C6].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.18, delay: idx * 0.038, type: idx % 2 === 0 ? 'sine' : 'triangle', gain: v * 0.5 });
        });
        break;

      case 'shieldProtect':
        this.playTone(ctx, { freq: 440, endFreq: 880, dur: 0.18, type: 'sine', gain: v * 0.56 });
        this.playTone(ctx, { freq: 659.25, endFreq: 1318.51, dur: 0.24, delay: 0.055, type: 'triangle', gain: v * 0.52 });
        this.playTone(ctx, { freq: 1760, dur: 0.22, delay: 0.11, type: 'sine', gain: v * 0.3 });
        break;

      case 'statBuff':
        [N.D5, N.Fs5, N.A5, N.D6].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.15, delay: idx * 0.042, type: 'triangle', gain: v * 0.54 });
          this.playTone(ctx, { freq: f * 2, dur: 0.1, delay: idx * 0.042 + 0.01, type: 'sine', gain: v * 0.22 });
        });
        break;

      case 'acidSizzle':
        // Dense fizz + randomized bubbling chemistry reaction
        this.playNoise(ctx, { dur: 0.42, filterType: 'highpass', freq: 2100, endFreq: 4200, q: 1.1, gain: v * 0.68 });
        [0.03, 0.08, 0.13, 0.19, 0.24, 0.3, 0.36].forEach((d, idx) => {
          const base = 380 + (idx % 4) * 145;
          this.playTone(ctx, { freq: base, endFreq: base * 1.85, dur: 0.048, delay: d, type: 'sine', gain: v * 0.36 });
        });
        break;

      case 'electrolysisZap':
        // Crackling high-voltage arc bursts
        this.playTone(ctx, { freq: 150, endFreq: 680, dur: 0.18, type: 'sawtooth', gain: v * 0.58, lowpass: 2400 });
        this.playNoise(ctx, { dur: 0.12, filterType: 'bandpass', freq: 3800, endFreq: 1600, q: 3.0, gain: v * 0.56 });
        this.playNoise(ctx, { dur: 0.1, delay: 0.12, filterType: 'bandpass', freq: 4400, endFreq: 2000, q: 3.4, gain: v * 0.52 });
        this.playTone(ctx, { freq: 987.77, endFreq: 1479.98, dur: 0.18, delay: 0.13, type: 'triangle', gain: v * 0.52 });
        break;

      case 'synthesize':
        // EPIC 3-stage Chemical Fusion Fanfare: sủi bọt -> tụ năng lượng plasma -> nổ kết tinh hợp âm Maj9!
        this.duckBgm(1.3);
        this.playNoise(ctx, { dur: 0.34, filterType: 'bandpass', freq: 720, endFreq: 4800, q: 2.2, gain: v * 0.56 });
        this.playTone(ctx, { freq: 196, endFreq: 880, dur: 0.28, type: 'sawtooth', gain: v * 0.55, lowpass: 2200 });
        this.playTone(ctx, { freq: 293.66, endFreq: 1174.66, dur: 0.28, type: 'triangle', gain: v * 0.45 });
        // Drop & crystalline chord burst
        this.playTone(ctx, { freq: 146.83, endFreq: 48, dur: 0.32, delay: 0.25, type: 'sine', gain: v * 1.2 });
        this.playNoise(ctx, { dur: 0.2, delay: 0.25, filterType: 'bandpass', freq: 2600, endFreq: 6200, q: 1.8, gain: v * 0.48 });
        [N.D5, N.Fs5, N.A5, N.Cs5 * 2, N.D6, N.E6].forEach((f, idx) => {
          this.playTone(ctx, {
            freq: f,
            dur: 0.44,
            delay: 0.25 + idx * 0.036,
            type: idx % 2 === 0 ? 'triangle' : 'sine',
            gain: v * 0.58,
          });
        });
        break;

      case 'synthesisFail':
        this.playTone(ctx, { freq: 250, endFreq: 165, dur: 0.16, type: 'sawtooth', gain: v * 0.54, lowpass: 950 });
        this.playTone(ctx, { freq: 180, endFreq: 115, dur: 0.24, delay: 0.12, type: 'sawtooth', gain: v * 0.54, lowpass: 800 });
        break;

      case 'unlockCompound':
        // Dazzling rare-discovery harp & golden bell cascade!
        this.duckBgm(1.4);
        [N.D5, N.Fs5, N.A5, N.D6, N.Fs5 * 2, N.A5 * 2].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.38, delay: idx * 0.058, type: 'triangle', gain: v * 0.66 });
          this.playTone(ctx, { freq: f, dur: 0.44, delay: idx * 0.058 + 0.015, type: 'sine', detune: 6, gain: v * 0.4 });
        });
        this.playNoise(ctx, { dur: 0.28, delay: 0.22, filterType: 'highpass', freq: 4500, endFreq: 7500, q: 1.5, gain: v * 0.24 });
        break;

      case 'attack':
        this.playNoise(ctx, { dur: 0.12, freq: 740, endFreq: 3100, q: 1.4, gain: v * 0.62 });
        this.playTone(ctx, { freq: 310, endFreq: 80, dur: 0.16, delay: 0.05, type: 'sawtooth', gain: v * 0.86, lowpass: 1550 });
        this.playTone(ctx, { freq: 155, endFreq: 40, dur: 0.2, delay: 0.07, type: 'sine', gain: v * 1.15 });
        break;

      case 'cardDestroy':
        this.playNoise(ctx, { dur: 0.24, filterType: 'bandpass', freq: 3200, endFreq: 520, q: 1.1, gain: v * 0.72 });
        this.playTone(ctx, { freq: 280, endFreq: 70, dur: 0.21, type: 'sawtooth', gain: v * 0.56, lowpass: 960 });
        [1760, 1396, 1046].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, endFreq: f * 0.7, dur: 0.08, delay: idx * 0.032, type: 'triangle', gain: v * 0.32 });
        });
        break;

      case 'damage':
      case 'lpDrain':
        this.playLpDrain(500);
        break;

      case 'lpHeal':
        [N.C5, N.E5, N.G5, N.B5, N.C6, N.E6].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.24, delay: idx * 0.042, type: 'sine', gain: v * 0.48 });
        });
        break;

      case 'turnStart':
        // Bright energetic duel turn-ready chime
        this.playTone(ctx, { freq: N.D4, dur: 0.1, type: 'triangle', gain: v * 0.52 });
        this.playTone(ctx, { freq: N.A4, dur: 0.14, delay: 0.06, type: 'triangle', gain: v * 0.64 });
        this.playTone(ctx, { freq: N.D5, dur: 0.24, delay: 0.11, type: 'triangle', gain: v * 0.68 });
        this.playTone(ctx, { freq: N.F5, dur: 0.26, delay: 0.11, type: 'sine', gain: v * 0.42 });
        break;

      case 'endTurn':
        this.playNoise(ctx, { dur: 0.08, freq: 1800, endFreq: 900, q: 1.8, gain: v * 0.26 });
        this.playTone(ctx, { freq: N.A4, endFreq: N.D4, dur: 0.13, type: 'triangle', gain: v * 0.48 });
        break;

      case 'timerTick':
        this.playTone(ctx, { freq: 1180, endFreq: 920, dur: 0.036, type: 'square', gain: v * 0.32, attack: 0.002, lowpass: 2400 });
        break;

      case 'challengeOpen':
        this.playTone(ctx, { freq: N.C5, dur: 0.1, type: 'triangle', gain: v * 0.55 });
        this.playTone(ctx, { freq: N.E5, dur: 0.11, delay: 0.065, type: 'triangle', gain: v * 0.58 });
        this.playTone(ctx, { freq: N.G5, dur: 0.13, delay: 0.13, type: 'triangle', gain: v * 0.62 });
        this.playTone(ctx, { freq: N.C6, dur: 0.22, delay: 0.195, type: 'sine', gain: v * 0.6 });
        break;

      case 'challengeCorrect':
        [N.C5, N.E5, N.G5, N.C6, N.E6].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.24, delay: idx * 0.062, type: 'triangle', gain: v * 0.66 });
        });
        break;

      case 'challengeWrong':
        this.playTone(ctx, { freq: 240, endFreq: 185, dur: 0.16, type: 'sawtooth', gain: v * 0.58, lowpass: 900 });
        this.playTone(ctx, { freq: 185, endFreq: 132, dur: 0.26, delay: 0.14, type: 'sawtooth', gain: v * 0.64, lowpass: 800 });
        break;

      case 'rankUp':
        this.duckBgm(1.6);
        [N.C5, N.E5, N.G5, N.C6, N.E6, N.G6].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.38, delay: idx * 0.072, type: 'triangle', gain: v * 0.74 });
          this.playTone(ctx, { freq: f / 2, dur: 0.38, delay: idx * 0.072, type: 'sine', gain: v * 0.36 });
        });
        break;

      case 'victory':
        // Triumphant harmonized victory fanfare!
        this.duckBgm(1.8);
        [
          { f: N.C5, d: 0, dur: 0.15 },
          { f: N.E5, d: 0.11, dur: 0.15 },
          { f: N.G5, d: 0.22, dur: 0.18 },
          { f: N.C6, d: 0.35, dur: 0.62 },
        ].forEach((n) => {
          this.playTone(ctx, { freq: n.f, dur: n.dur, delay: n.d, type: 'sawtooth', gain: v * 0.56, lowpass: 3200 });
          this.playTone(ctx, { freq: n.f, dur: n.dur, delay: n.d, type: 'triangle', detune: 6, gain: v * 0.52 });
        });
        // Final warm major chord
        [N.C3, N.G3, N.E4, N.G4, N.E5].forEach((f) => {
          this.playTone(ctx, { freq: f, dur: 0.66, delay: 0.35, type: 'triangle', gain: v * 0.34 });
        });
        break;

      case 'defeat':
        this.duckBgm(1.6);
        [
          { f: N.F4, ef: N.E4, d: 0, dur: 0.22 },
          { f: N.D4, ef: N.C4, d: 0.19, dur: 0.24 },
          { f: N.A3, ef: N.G3, d: 0.4, dur: 0.58 },
        ].forEach((n) => {
          this.playTone(ctx, { freq: n.f, endFreq: n.ef, dur: n.dur, delay: n.d, type: 'sawtooth', gain: v * 0.58, lowpass: 950 });
          this.playTone(ctx, { freq: n.f / 2, endFreq: n.ef / 2, dur: n.dur, delay: n.d, type: 'sine', gain: v * 0.45 });
        });
        break;
    }
  }
}

export const audioService = new AudioService();
