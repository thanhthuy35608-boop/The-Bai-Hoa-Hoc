using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Cards;
using ChemistryCardGame.Core.Common;

namespace ChemistryCardGame.Core.Gameplay;

public sealed class ActiveChallengeState
{
    public Guid ChallengeInstanceId { get; }
    public Guid PlayerId { get; }
    public CardInstance ChallengeCard { get; }
    public QuestionDefinition Question { get; }
    public IReadOnlyList<ChallengeOptionViewDto> ShuffledOptions { get; }
    public string CorrectDisplayKey { get; }
    public string CorrectOptionText { get; }
    public DateTime OpenedAtUtc { get; }
    public DateTime ExpiresAtUtc { get; }
    public bool IsResolved { get; internal set; }

    public ActiveChallengeState(
        Guid challengeInstanceId,
        Guid playerId,
        CardInstance challengeCard,
        QuestionDefinition question,
        IReadOnlyList<ChallengeOptionViewDto> shuffledOptions,
        string correctDisplayKey,
        string correctOptionText,
        DateTime openedAtUtc,
        DateTime expiresAtUtc)
    {
        ChallengeInstanceId = challengeInstanceId;
        PlayerId = playerId;
        ChallengeCard = challengeCard;
        Question = question;
        ShuffledOptions = shuffledOptions;
        CorrectDisplayKey = correctDisplayKey;
        CorrectOptionText = correctOptionText;
        OpenedAtUtc = openedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public ChallengePromptDto ToClientPrompt(DateTime utcNow)
    {
        var rem = Math.Max(0, (int)Math.Ceiling((ExpiresAtUtc - utcNow).TotalSeconds));
        return new ChallengePromptDto(
            ChallengeInstanceId,
            Question.QuestionCode,
            Question.CardTitle,
            Question.Prompt,
            ShuffledOptions,
            ExpiresAtUtc,
            rem,
            Question.RewardLp);
    }
}

/// <summary>
/// Quản lý câu hỏi Thử Thách 20s phía Server:
/// xáo A/B/C/D, giấu đáp án đúng khỏi Client, khóa 1 lần trả lời, +300 LP (trần 5.000), max 1/lượt & 3/trận.
/// </summary>
public sealed class QuestionResolver
{
    private static readonly string[] DisplayKeys = ["A", "B", "C", "D"];

    public ActiveChallengeState OpenChallenge(
        PlayerMatchState actor,
        CardInstance challengeCard,
        QuestionDefinition question,
        IRandomProvider random,
        DateTime utcNow,
        GameRulesConfig rules,
        bool triggeredOnDraw = false)
    {
        if (challengeCard.Definition is not ChallengeCard)
            throw new MatchRuleViolationException("Lá đã chọn không phải là lá Thử Thách.");
        if (!triggeredOnDraw)
        {
            if (actor.ChallengesUsedThisTurn >= rules.MaxChallengesPerTurn)
                throw new MatchRuleViolationException($"Mỗi người chỉ được kích hoạt tối đa {rules.MaxChallengesPerTurn} lá Thử Thách mỗi lượt.");
            if (actor.ChallengesUsedThisMatch >= rules.MaxChallengesPerMatch)
                throw new MatchRuleViolationException($"Mỗi người chỉ được kích hoạt tối đa {rules.MaxChallengesPerMatch} lá Thử Thách mỗi trận.");
        }

        // Xáo thứ tự 4 đáp án bằng Fisher-Yates (không gửi đáp án đúng về client)
        var entries = question.Options.Select(kv => (OriginalKey: kv.Key, Text: kv.Value)).ToList();
        for (var i = entries.Count - 1; i > 0; i--)
        {
            var j = random.NextInt(0, i + 1);
            (entries[i], entries[j]) = (entries[j], entries[i]);
        }

        var shuffled = new List<ChallengeOptionViewDto>(4);
        var correctDisplayKey = "A";
        var correctText = string.Empty;

        for (var i = 0; i < 4; i++)
        {
            var displayKey = DisplayKeys[i];
            shuffled.Add(new ChallengeOptionViewDto(displayKey, entries[i].Text));
            if (entries[i].OriginalKey.Equals(question.CorrectOption, StringComparison.OrdinalIgnoreCase))
            {
                correctDisplayKey = displayKey;
                correctText = entries[i].Text;
            }
        }

        if (actor.DedicatedChallengeCard is null || challengeCard.InstanceId != actor.DedicatedChallengeCard.InstanceId)
            actor.Hand.Remove(challengeCard);
        challengeCard.Zone = CardZone.ChallengePending;
        actor.ChallengesUsedThisTurn++;
        actor.ChallengesUsedThisMatch++;

        var timeout = question.TimeLimitSeconds > 0 ? question.TimeLimitSeconds : rules.ChallengeTimeLimitSeconds;
        return new ActiveChallengeState(
            Guid.NewGuid(),
            actor.PlayerId,
            challengeCard,
            question,
            shuffled,
            correctDisplayKey,
            correctText,
            utcNow,
            utcNow.AddSeconds(timeout));
    }

    public ChallengeOutcomeDto ResolveAnswer(
        PlayerMatchState actor,
        ActiveChallengeState active,
        string? selectedDisplayKey,
        DateTime utcNow,
        GameRulesConfig rules)
    {
        if (active.IsResolved)
            throw new MatchRuleViolationException("Câu hỏi Thử Thách này đã được chấm và khóa đáp án.");
        if (active.PlayerId != actor.PlayerId)
            throw new UnauthorizedMatchActionException("Chỉ người kích hoạt lá Thử Thách mới được trả lời.");

        var normalized = selectedDisplayKey?.Trim().ToUpperInvariant() ?? string.Empty;
        var timedOut = utcNow > active.ExpiresAtUtc || string.IsNullOrEmpty(normalized);
        var isCorrect = !timedOut && normalized.Equals(active.CorrectDisplayKey, StringComparison.OrdinalIgnoreCase);

        var reward = 0;
        if (isCorrect)
        {
            var rawReward = active.Question.RewardLp > 0 ? active.Question.RewardLp : rules.ChallengeCorrectRewardLp;
            reward = actor.LifePoints.Heal(rawReward);
        }

        active.IsResolved = true;
        actor.SendToGraveyard(active.ChallengeCard);

        return new ChallengeOutcomeDto(
            active.Question.QuestionCode,
            timedOut ? "TIMEOUT" : normalized,
            isCorrect,
            timedOut,
            reward,
            active.CorrectDisplayKey,
            active.CorrectOptionText,
            active.Question.Explanation);
    }
}
