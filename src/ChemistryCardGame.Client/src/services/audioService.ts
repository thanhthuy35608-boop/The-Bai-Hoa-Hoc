import type { AudioSettingsDto } from '../types/api';

const AUDIO_STORAGE_KEY = 'hhct_nhom2_audio_settings';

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
  bgmVolume: 0.3,
  sfxVolume: 0.75,
  masterVolume: 1.0,
  masterMuted: false,
};

/**
 * AudioService V3 — Bộ tổng hợp âm thanh đa lớp Web Audio API:
 * - Hỗ trợ âm lượng tổng (Master), nhạc nền (BGM), hiệu ứng (SFX) & bật/tắt nhanh (phím M).
 * - Kiểm soát chống chồng chéo âm thanh (throttle/polyphony guard).
 * - Âm thanh tổng hợp hợp chất đặc biệt dạng phản ứng hóa học + hòa âm pha lê.
 */
class AudioService {
  private ctx: AudioContext | null = null;
  private bgmGain: GainNode | null = null;
  private noiseBuffer: AudioBuffer | null = null;
  private bgmTimer: number | null = null;
  private bgmStep = 0;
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

  private getEffectiveBgmGain(): number {
    if (this.settings.masterMuted || !this.settings.bgmEnabled) return 0;
    return this.settings.masterVolume * this.settings.bgmVolume * 0.14;
  }

  private getEffectiveSfxGain(): number {
    if (this.settings.masterMuted || !this.settings.sfxEnabled) return 0;
    return this.settings.masterVolume * this.settings.sfxVolume * 0.26;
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

    if (this.bgmGain && this.ctx) {
      this.bgmGain.gain.setTargetAtTime(this.getEffectiveBgmGain(), this.ctx.currentTime, 0.08);
    }

    if (this.settings.bgmEnabled && !this.settings.masterMuted) {
      this.ensureBgmLoop();
    } else {
      this.stopBgmLoop();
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
      this.bgmGain = this.ctx.createGain();
      this.bgmGain.gain.value = this.getEffectiveBgmGain();
      this.bgmGain.connect(this.ctx.destination);
      this.noiseBuffer = this.createNoiseBuffer(this.ctx, 1.0);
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
    if (!this.settings.bgmEnabled || this.settings.masterMuted) return;
    this.ensureContext();
    this.ensureBgmLoop();
  }

  private ensureBgmLoop(): void {
    if (this.bgmTimer !== null || !this.settings.bgmEnabled || this.settings.masterMuted) return;
    const melody = [261.63, 329.63, 392.0, 440.0, 392.0, 329.63, 293.66, 329.63];
    const bass = [130.81, 130.81, 110.0, 110.0, 87.31, 87.31, 98.0, 98.0];
    this.bgmTimer = window.setInterval(() => {
      if (this.getEffectiveBgmGain() <= 0 || !this.ctx || !this.bgmGain || this.ctx.state !== 'running') return;
      const step = this.bgmStep++;
      const now = this.ctx.currentTime;

      const freq = melody[step % melody.length];
      const osc = this.ctx.createOscillator();
      const filter = this.ctx.createBiquadFilter();
      const env = this.ctx.createGain();
      osc.type = 'triangle';
      osc.frequency.value = freq;
      filter.type = 'lowpass';
      filter.frequency.value = 1100;
      env.gain.setValueAtTime(0.001, now);
      env.gain.exponentialRampToValueAtTime(0.24, now + 0.12);
      env.gain.exponentialRampToValueAtTime(0.001, now + 0.8);
      osc.connect(filter);
      filter.connect(env);
      env.connect(this.bgmGain);
      osc.start(now);
      osc.stop(now + 0.85);

      if (step % 2 === 0) {
        const bFreq = bass[(step / 2) % bass.length];
        const bOsc = this.ctx.createOscillator();
        const bEnv = this.ctx.createGain();
        bOsc.type = 'sine';
        bOsc.frequency.value = bFreq;
        bEnv.gain.setValueAtTime(0.001, now);
        bEnv.gain.exponentialRampToValueAtTime(0.28, now + 0.2);
        bEnv.gain.exponentialRampToValueAtTime(0.001, now + 1.55);
        bOsc.connect(bEnv);
        bEnv.connect(this.bgmGain);
        bOsc.start(now);
        bOsc.stop(now + 1.6);
      }
    }, 860);
  }

  private stopBgmLoop(): void {
    if (this.bgmTimer !== null) {
      window.clearInterval(this.bgmTimer);
      this.bgmTimer = null;
    }
  }

  private duckBgm(durationSec = 1.0): void {
    if (!this.ctx || !this.bgmGain || this.getEffectiveBgmGain() <= 0) return;
    const now = this.ctx.currentTime;
    const normal = this.getEffectiveBgmGain();
    this.bgmGain.gain.cancelScheduledValues(now);
    this.bgmGain.gain.setTargetAtTime(normal * 0.2, now, 0.04);
    this.bgmGain.gain.setTargetAtTime(normal, now + durationSec, 0.25);
  }

  private isThrottled(key: string, minGapMs: number): boolean {
    const now = performance.now();
    const prev = this.lastPlayedAt.get(key) ?? 0;
    if (now - prev < minGapMs) return true;
    this.lastPlayedAt.set(key, now);
    return false;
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
    }
  ): void {
    const start = ctx.currentTime + (opts.delay ?? 0);
    const osc = ctx.createOscillator();
    const env = ctx.createGain();
    osc.type = opts.type ?? 'triangle';
    osc.frequency.setValueAtTime(Math.max(20, opts.freq), start);
    if (opts.endFreq && opts.endFreq !== opts.freq) {
      osc.frequency.exponentialRampToValueAtTime(Math.max(20, opts.endFreq), start + opts.dur);
    }

    const peak = Math.max(0.002, opts.gain ?? 0.2);
    const attack = opts.attack ?? 0.01;
    env.gain.setValueAtTime(0.0008, start);
    env.gain.linearRampToValueAtTime(peak, start + attack);
    env.gain.exponentialRampToValueAtTime(0.0008, start + opts.dur);

    if (opts.lowpass) {
      const filter = ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = opts.lowpass;
      osc.connect(filter);
      filter.connect(env);
    } else {
      osc.connect(env);
    }

    env.connect(ctx.destination);
    osc.start(start);
    osc.stop(start + opts.dur + 0.02);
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
    env.gain.linearRampToValueAtTime(peak, start + 0.012);
    env.gain.exponentialRampToValueAtTime(0.0008, start + opts.dur);

    src.connect(filter);
    filter.connect(env);
    env.connect(ctx.destination);
    src.start(start);
    src.stop(start + opts.dur + 0.02);
  }

  playLpDrain(damageAmount = 500): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0 || this.isThrottled('lpDrain', 140)) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    const ticks = Math.min(18, Math.max(7, Math.round(damageAmount / 75)));
    const interval = 0.026;
    this.playTone(ctx, { freq: 210, endFreq: 68, dur: 0.13, type: 'sawtooth', gain: v * 0.8, lowpass: 850 });

    for (let i = 0; i < ticks; i++) {
      const progress = i / Math.max(1, ticks - 1);
      const tickFreq = 1650 - progress * 600;
      this.playTone(ctx, {
        freq: tickFreq,
        endFreq: tickFreq * 0.92,
        dur: 0.022,
        delay: 0.04 + i * interval,
        type: 'square',
        gain: v * (0.38 - progress * 0.08),
        attack: 0.002,
        lowpass: 2600,
      });
    }

    const endDelay = 0.05 + ticks * interval;
    this.playTone(ctx, { freq: 620, endFreq: 420, dur: 0.14, delay: endDelay, type: 'triangle', gain: v * 0.7 });
  }

  playAttackClash(damageToDefender = 500, damageToAttacker = 0, destroyed = false): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0 || this.isThrottled('attackClash', 180)) return;
    const ctx = this.ensureContext();
    if (!ctx) return;

    this.playNoise(ctx, { dur: 0.2, filterType: 'bandpass', freq: 520, endFreq: 3100, q: 1.4, gain: v * 0.8 });
    this.playTone(ctx, { freq: 240, endFreq: 740, dur: 0.15, type: 'sawtooth', gain: v * 0.58, lowpass: 2100 });

    this.playTone(ctx, { freq: 165, endFreq: 38, dur: 0.25, delay: 0.13, type: 'sine', gain: v * 1.35 });
    this.playTone(ctx, { freq: 380, endFreq: 95, dur: 0.18, delay: 0.13, type: 'sawtooth', gain: v * 0.85, lowpass: 1500 });
    this.playNoise(ctx, { dur: 0.16, delay: 0.13, filterType: 'lowpass', freq: 2300, endFreq: 260, gain: v * 0.9 });
    this.playTone(ctx, { freq: 1520, endFreq: 960, dur: 0.11, delay: 0.14, type: 'triangle', gain: v * 0.45 });

    if (destroyed) {
      window.setTimeout(() => this.playSfx('cardDestroy'), 250);
    }

    const maxDmg = Math.max(damageToDefender, damageToAttacker);
    if (maxDmg > 0) {
      window.setTimeout(() => this.playLpDrain(maxDmg), 310);
    }
  }

  playSfx(kind: SfxKind): void {
    const v = this.getEffectiveSfxGain();
    if (v <= 0) return;

    // Chống chồng chéo âm thanh liên tục
    const gap = kind === 'cardHover' ? 85 : kind === 'timerTick' ? 250 : 45;
    if (this.isThrottled(kind, gap)) return;

    const ctx = this.ensureContext();
    if (!ctx) return;

    switch (kind) {
      case 'click':
        this.playTone(ctx, { freq: 700, endFreq: 880, dur: 0.05, type: 'sine', gain: v * 0.5 });
        break;

      case 'matchStart':
        this.duckBgm(1.0);
        [392.0, 523.25, 659.25, 783.99].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.22, delay: idx * 0.075, type: 'triangle', gain: v * 0.72 });
        });
        break;

      case 'cardHover':
        this.playNoise(ctx, { dur: 0.038, freq: 2600, endFreq: 1700, q: 2.2, gain: v * 0.25 });
        break;

      case 'cardSelect':
        this.playNoise(ctx, { dur: 0.05, freq: 2200, endFreq: 3100, q: 2.0, gain: v * 0.34 });
        this.playTone(ctx, { freq: 520, endFreq: 740, dur: 0.065, type: 'triangle', gain: v * 0.42 });
        break;

      case 'cardDraw':
        this.playNoise(ctx, { dur: 0.1, freq: 1100, endFreq: 2800, q: 1.5, gain: v * 0.52 });
        this.playTone(ctx, { freq: 440, endFreq: 660, dur: 0.085, delay: 0.03, type: 'sine', gain: v * 0.34 });
        break;

      case 'cardPlace':
        this.playNoise(ctx, { dur: 0.075, freq: 1400, endFreq: 420, q: 1.2, gain: v * 0.62 });
        this.playTone(ctx, { freq: 165, endFreq: 54, dur: 0.13, type: 'triangle', gain: v * 1.1 });
        this.playTone(ctx, { freq: 523.25, endFreq: 659.25, dur: 0.12, delay: 0.04, type: 'sine', gain: v * 0.5 });
        break;

      case 'positionChange':
        this.playNoise(ctx, { dur: 0.08, freq: 1800, endFreq: 950, q: 2.0, gain: v * 0.45 });
        this.playTone(ctx, { freq: 380, endFreq: 560, dur: 0.075, delay: 0.02, type: 'triangle', gain: v * 0.52 });
        this.playTone(ctx, { freq: 720, dur: 0.05, delay: 0.085, type: 'sine', gain: v * 0.38 });
        break;

      case 'trapSet':
        this.playNoise(ctx, { dur: 0.085, freq: 1200, endFreq: 500, q: 2.2, gain: v * 0.46 });
        this.playTone(ctx, { freq: 340, endFreq: 190, dur: 0.13, type: 'triangle', gain: v * 0.62 });
        break;

      case 'trapTrigger':
        this.playTone(ctx, { freq: 920, endFreq: 640, dur: 0.14, type: 'sawtooth', gain: v * 0.78, lowpass: 2400 });
        this.playTone(ctx, { freq: 1240, endFreq: 860, dur: 0.22, delay: 0.1, type: 'sawtooth', gain: v * 0.82, lowpass: 2600 });
        this.playTone(ctx, { freq: 180, endFreq: 95, dur: 0.26, delay: 0.09, type: 'triangle', gain: v * 0.85 });
        break;

      case 'spellCast':
        this.playNoise(ctx, { dur: 0.15, freq: 2400, endFreq: 4200, q: 2.5, gain: v * 0.34 });
        this.playTone(ctx, { freq: 523.25, dur: 0.13, type: 'sine', gain: v * 0.58 });
        this.playTone(ctx, { freq: 659.25, dur: 0.15, delay: 0.055, type: 'sine', gain: v * 0.58 });
        this.playTone(ctx, { freq: 1046.5, dur: 0.2, delay: 0.11, type: 'triangle', gain: v * 0.52 });
        break;

      case 'shieldProtect':
        this.playTone(ctx, { freq: 440, endFreq: 880, dur: 0.18, type: 'sine', gain: v * 0.58 });
        this.playTone(ctx, { freq: 659.25, endFreq: 1318.5, dur: 0.22, delay: 0.06, type: 'triangle', gain: v * 0.48 });
        break;

      case 'statBuff':
        [440, 554.37, 659.25, 880].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.14, delay: idx * 0.045, type: 'triangle', gain: v * 0.52 });
        });
        break;

      case 'acidSizzle':
        this.playNoise(ctx, { dur: 0.34, filterType: 'highpass', freq: 2200, endFreq: 3800, q: 1.0, gain: v * 0.7 });
        [0.04, 0.11, 0.17, 0.24, 0.29].forEach((d, idx) => {
          this.playTone(ctx, {
            freq: 420 + idx * 95,
            endFreq: 760 + idx * 110,
            dur: 0.045,
            delay: d,
            type: 'sine',
            gain: v * 0.34,
          });
        });
        break;

      case 'electrolysisZap':
        this.playTone(ctx, { freq: 140, endFreq: 520, dur: 0.17, type: 'sawtooth', gain: v * 0.58, lowpass: 1900 });
        this.playNoise(ctx, { dur: 0.17, filterType: 'bandpass', freq: 3400, endFreq: 1600, q: 3.0, gain: v * 0.52 });
        this.playTone(ctx, { freq: 880, endFreq: 1174.66, dur: 0.15, delay: 0.14, type: 'triangle', gain: v * 0.52 });
        break;

      case 'synthesize':
        // Hiệu ứng phản ứng hóa học đặc biệt: sủi bọt phản ứng -> tụ năng lượng -> bùng nổ kết tinh pha lê!
        this.duckBgm(1.1);
        this.playNoise(ctx, { dur: 0.32, filterType: 'bandpass', freq: 780, endFreq: 4200, q: 2.6, gain: v * 0.56 });
        this.playTone(ctx, { freq: 196, endFreq: 784, dur: 0.28, type: 'triangle', gain: v * 0.65 });
        this.playTone(ctx, { freq: 130.81, endFreq: 55, dur: 0.28, delay: 0.24, type: 'sine', gain: v * 1.15 });
        [523.25, 659.25, 783.99, 1046.5, 1318.51].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.36, delay: 0.24 + idx * 0.045, type: idx % 2 === 0 ? 'triangle' : 'sine', gain: v * 0.62 });
        });
        break;

      case 'synthesisFail':
        this.playTone(ctx, { freq: 240, endFreq: 165, dur: 0.16, type: 'sawtooth', gain: v * 0.58, lowpass: 950 });
        this.playTone(ctx, { freq: 175, endFreq: 120, dur: 0.22, delay: 0.13, type: 'sawtooth', gain: v * 0.55, lowpass: 800 });
        break;

      case 'unlockCompound':
        // Fanfare mở khóa hợp chất mới trong bộ sưu tập
        this.duckBgm(1.2);
        [587.33, 739.99, 880.0, 1174.66, 1479.98].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.32, delay: idx * 0.065, type: 'sine', gain: v * 0.72 });
        });
        break;

      case 'attack':
        this.playNoise(ctx, { dur: 0.11, freq: 700, endFreq: 2600, q: 1.4, gain: v * 0.62 });
        this.playTone(ctx, { freq: 290, endFreq: 82, dur: 0.15, delay: 0.055, type: 'sawtooth', gain: v * 0.9, lowpass: 1400 });
        this.playTone(ctx, { freq: 145, endFreq: 42, dur: 0.19, delay: 0.075, type: 'sine', gain: v * 1.18 });
        break;

      case 'cardDestroy':
        this.playNoise(ctx, { dur: 0.2, filterType: 'bandpass', freq: 2800, endFreq: 600, q: 1.1, gain: v * 0.7 });
        this.playTone(ctx, { freq: 260, endFreq: 75, dur: 0.19, type: 'sawtooth', gain: v * 0.58, lowpass: 900 });
        break;

      case 'damage':
      case 'lpDrain':
        this.playLpDrain(500);
        break;

      case 'lpHeal':
        [523.25, 659.25, 783.99, 987.77, 1046.5].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.2, delay: idx * 0.05, type: 'sine', gain: v * 0.52 });
        });
        break;

      case 'turnStart':
        this.playTone(ctx, { freq: 392.0, dur: 0.11, type: 'triangle', gain: v * 0.6 });
        this.playTone(ctx, { freq: 523.25, dur: 0.2, delay: 0.08, type: 'triangle', gain: v * 0.7 });
        this.playTone(ctx, { freq: 783.99, dur: 0.22, delay: 0.11, type: 'sine', gain: v * 0.42 });
        break;

      case 'endTurn':
        this.playTone(ctx, { freq: 523.25, endFreq: 392.0, dur: 0.12, type: 'triangle', gain: v * 0.5 });
        break;

      case 'timerTick':
        this.playTone(ctx, { freq: 1080, endFreq: 860, dur: 0.038, type: 'square', gain: v * 0.32, attack: 0.002, lowpass: 2200 });
        break;

      case 'challengeOpen':
        this.playTone(ctx, { freq: 440, dur: 0.1, type: 'sine', gain: v * 0.55 });
        this.playTone(ctx, { freq: 659.25, dur: 0.11, delay: 0.075, type: 'sine', gain: v * 0.6 });
        this.playTone(ctx, { freq: 880, dur: 0.18, delay: 0.15, type: 'triangle', gain: v * 0.62 });
        break;

      case 'challengeCorrect':
        [523.25, 659.25, 783.99, 1046.5].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.22, delay: idx * 0.075, type: 'triangle', gain: v * 0.68 });
        });
        break;

      case 'challengeWrong':
        this.playTone(ctx, { freq: 230, endFreq: 185, dur: 0.16, type: 'sawtooth', gain: v * 0.6, lowpass: 900 });
        this.playTone(ctx, { freq: 185, endFreq: 140, dur: 0.24, delay: 0.15, type: 'sawtooth', gain: v * 0.65, lowpass: 800 });
        break;

      case 'rankUp':
        this.duckBgm(1.5);
        [523.25, 659.25, 783.99, 1046.5, 1318.5, 1567.98].forEach((f, idx) => {
          this.playTone(ctx, { freq: f, dur: 0.34, delay: idx * 0.08, type: 'triangle', gain: v * 0.78 });
        });
        break;

      case 'victory':
        this.duckBgm(1.6);
        this.playTone(ctx, { freq: 523.25, dur: 0.18, type: 'triangle', gain: v * 0.78 });
        this.playTone(ctx, { freq: 659.25, dur: 0.18, delay: 0.12, type: 'triangle', gain: v * 0.78 });
        this.playTone(ctx, { freq: 783.99, dur: 0.22, delay: 0.24, type: 'triangle', gain: v * 0.82 });
        this.playTone(ctx, { freq: 1046.5, dur: 0.52, delay: 0.36, type: 'sine', gain: v * 0.88 });
        this.playTone(ctx, { freq: 523.25, dur: 0.52, delay: 0.36, type: 'triangle', gain: v * 0.62 });
        break;

      case 'defeat':
        this.duckBgm(1.4);
        this.playTone(ctx, { freq: 349.23, endFreq: 329.63, dur: 0.2, type: 'sawtooth', gain: v * 0.65, lowpass: 1000 });
        this.playTone(ctx, { freq: 293.66, endFreq: 261.63, dur: 0.22, delay: 0.18, type: 'sawtooth', gain: v * 0.65, lowpass: 900 });
        this.playTone(ctx, { freq: 220.0, endFreq: 164.81, dur: 0.5, delay: 0.38, type: 'sawtooth', gain: v * 0.72, lowpass: 750 });
        break;
    }
  }
}

export const audioService = new AudioService();
