import { useEffect, useRef, useState } from 'react';
import type { ChallengeOutcomeDto, ChallengePromptDto } from '../types/api';
import { audioService } from '../services/audioService';

export function ChallengeQuestionModal({
  prompt,
  outcome,
  busy,
  onSubmitAnswer,
  onDismissOutcome,
}: {
  prompt?: ChallengePromptDto | null;
  outcome?: ChallengeOutcomeDto | null;
  busy: boolean;
  onSubmitAnswer: (displayKey: string) => Promise<void>;
  onDismissOutcome: () => void;
}) {
  const [secondsLeft, setSecondsLeft] = useState<number>(prompt?.remainingSeconds ?? 20);
  const [lockedKey, setLockedKey] = useState<string | null>(null);
  const lastTickSecRef = useRef<number>(-1);

  useEffect(() => {
    if (!prompt) {
      setLockedKey(null);
      lastTickSecRef.current = -1;
      return;
    }
    setLockedKey(null);
    const update = () => {
      const diff = Math.max(0, Math.ceil((new Date(prompt.expiresAtUtc).getTime() - Date.now()) / 1000));
      setSecondsLeft(diff);
      if (diff > 0 && diff <= 5 && diff !== lastTickSecRef.current) {
        lastTickSecRef.current = diff;
        audioService.playSfx('timerTick');
      }
    };
    update();
    const timer = window.setInterval(update, 500);
    return () => window.clearInterval(timer);
  }, [prompt]);

  if (!prompt && !outcome) return null;

  return (
    <div className="modal-backdrop">
      <div className="modal-box" style={{ maxWidth: 640, borderColor: 'var(--cat-challenge)' }}>
        {prompt ? (
          <>
            <div className="modal-header">
              <div>
                <h3 className="section-title" style={{ color: 'var(--cat-challenge)' }}>
                  ❓ THỬ THÁCH HÓA HỌC · {prompt.questionCode} ({prompt.cardTitle})
                </h3>
                <p className="muted-text">
                  Rút ngẫu nhiên 1/100 câu hỏi THCS · Trả lời đúng trong 20 giây: +{prompt.rewardLp} LP (tối đa 5.000 LP)
                </p>
              </div>
              <div
                style={{
                  fontFamily: 'var(--font-mono)',
                  fontSize: 22,
                  fontWeight: 800,
                  color: secondsLeft <= 5 ? '#ff6b66' : 'var(--cat-challenge)',
                  padding: '4px 12px',
                  borderRadius: 8,
                  border: '1px solid var(--cat-challenge)',
                  background: 'var(--bg-card-formula)',
                }}
              >
                ⏱ {secondsLeft}s
              </div>
            </div>

            <div className="lab-panel" style={{ marginBottom: 16, fontSize: 16, fontWeight: 700, lineHeight: 1.5 }}>
              {prompt.prompt}
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
              {prompt.shuffledOptions.map((opt) => (
                <button
                  key={opt.displayKey}
                  type="button"
                  className="mode-card"
                  style={{
                    padding: '12px 14px',
                    borderColor: lockedKey === opt.displayKey ? 'var(--cat-challenge)' : 'rgba(255, 220, 102, 0.35)',
                  }}
                  disabled={busy || lockedKey !== null || secondsLeft <= 0}
                  onClick={() => {
                    setLockedKey(opt.displayKey);
                    void onSubmitAnswer(opt.displayKey);
                  }}
                >
                  <div>
                    <strong style={{ color: 'var(--cat-challenge)', marginRight: 8 }}>{opt.displayKey}.</strong>
                    <span>{opt.text}</span>
                  </div>
                </button>
              ))}
            </div>
          </>
        ) : outcome ? (
          <>
            <div className="modal-header">
              <h3
                className="section-title"
                style={{ color: outcome.isCorrect ? 'var(--cat-spell)' : '#ff8c88' }}
              >
                {outcome.isCorrect
                  ? `✅ CHÍNH XÁC! +${outcome.rewardedLp} LP`
                  : outcome.timedOut
                  ? '⏰ HẾT 20 GIÂY — 0 LP THƯỞNG'
                  : '❌ CHƯA CHÍNH XÁC — 0 LP THƯỞNG (KHÔNG TRỪ LP)'}
              </h3>
              <button className="btn btn-primary btn-sm" onClick={onDismissOutcome}>
                Tiếp tục trận đấu
              </button>
            </div>
            <div className="lab-panel" style={{ marginBottom: 14 }}>
              <p style={{ margin: '0 0 8px' }}>
                Đáp án đúng:{' '}
                <strong style={{ color: 'var(--cat-spell)' }}>
                  {outcome.correctDisplayKey}. {outcome.correctText}
                </strong>
              </p>
              <div className="form-label" style={{ color: 'var(--cat-element)', marginBottom: 4 }}>
                Giải thích kiến thức THCS
              </div>
              <p style={{ margin: 0, fontSize: 14, lineHeight: 1.55 }}>{outcome.explanation}</p>
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
              <button className="btn btn-primary" onClick={onDismissOutcome}>
                Đóng & Tiếp tục
              </button>
            </div>
          </>
        ) : null}
      </div>
    </div>
  );
}
