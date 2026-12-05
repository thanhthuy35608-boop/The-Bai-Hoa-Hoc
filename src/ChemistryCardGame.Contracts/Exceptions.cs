namespace ChemistryCardGame.Contracts;

/// <summary>
/// Lớp ngoại lệ cơ sở thống nhất của toàn bộ hệ thống Hóa Học Chiến Thuật.
/// </summary>
public abstract class ChemistryGameException : Exception
{
    public string ErrorCode { get; }
    public int HttpStatusCode { get; }

    protected ChemistryGameException(string errorCode, string message, int httpStatusCode = 400, Exception? innerException = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        HttpStatusCode = httpStatusCode;
    }
}

public sealed class InvalidCardDataException : ChemistryGameException
{
    public InvalidCardDataException(string message, Exception? innerException = null)
        : base("INVALID_CARD_DATA", message, 500, innerException) { }
}

public sealed class InvalidDeckException : ChemistryGameException
{
    public InvalidDeckException(string message)
        : base("INVALID_DECK", message, 400) { }
}

public sealed class RoomNotFoundException : ChemistryGameException
{
    public RoomNotFoundException(string roomCode)
        : base("ROOM_NOT_FOUND", $"Không tìm thấy phòng với mã '{roomCode}'.", 404) { }
}

public sealed class RoomStateException : ChemistryGameException
{
    public RoomStateException(string message)
        : base("ROOM_STATE_INVALID", message, 409) { }
}

public sealed class MatchRuleViolationException : ChemistryGameException
{
    public MatchRuleViolationException(string message)
        : base("MATCH_RULE_VIOLATION", message, 400) { }
}

public sealed class InsufficientSynthesisMaterialsException : ChemistryGameException
{
    public InsufficientSynthesisMaterialsException(string message)
        : base("INSUFFICIENT_SYNTHESIS_MATERIALS", message, 400) { }
}

public sealed class SaveCorruptedException : ChemistryGameException
{
    public SaveCorruptedException(string message, Exception? innerException = null)
        : base("SAVE_CORRUPTED", message, 422, innerException) { }
}

public sealed class UnauthorizedMatchActionException : ChemistryGameException
{
    public UnauthorizedMatchActionException(string message)
        : base("UNAUTHORIZED_MATCH_ACTION", message, 403) { }
}
