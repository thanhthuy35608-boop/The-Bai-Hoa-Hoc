using ChemistryCardGame.Contracts;

namespace ChemistryCardGame.Core.Common;

public sealed class QuestionDefinition
{
    public string QuestionCode { get; }
    public int SourceIndex { get; }
    public string CardTitle { get; }
    public string Prompt { get; }
    public IReadOnlyDictionary<string, string> Options { get; }
    public string CorrectOption { get; }
    public string Explanation { get; }
    public int TimeLimitSeconds { get; }
    public int RewardLp { get; }
    public bool IsStandardMatchQuestion { get; }
    public string? LinkedCardCode { get; }

    public QuestionDefinition(
        string questionCode,
        int sourceIndex,
        string cardTitle,
        string prompt,
        IReadOnlyDictionary<string, string> options,
        string correctOption,
        string explanation,
        int timeLimitSeconds,
        int rewardLp,
        bool isStandardMatchQuestion,
        string? linkedCardCode)
    {
        if (string.IsNullOrWhiteSpace(questionCode))
            throw new InvalidCardDataException("QuestionCode không được rỗng.");
        if (options is null || options.Count != 4 || !options.ContainsKey(correctOption))
            throw new InvalidCardDataException($"Câu hỏi '{questionCode}' phải có đủ 4 đáp án A/B/C/D và đáp án đúng hợp lệ.");
        if (timeLimitSeconds <= 0)
            throw new InvalidCardDataException($"Thời gian câu hỏi '{questionCode}' phải lớn hơn 0.");

        QuestionCode = questionCode.Trim();
        SourceIndex = sourceIndex;
        CardTitle = cardTitle.Trim();
        Prompt = prompt.Trim();
        Options = new Dictionary<string, string>(options);
        CorrectOption = correctOption.Trim().ToUpperInvariant();
        Explanation = explanation.Trim();
        TimeLimitSeconds = timeLimitSeconds;
        RewardLp = rewardLp;
        IsStandardMatchQuestion = isStandardMatchQuestion;
        LinkedCardCode = linkedCardCode;
    }
}
