namespace ChemistryCardGame.Contracts;

public enum CardCategory
{
    Element = 1,
    Compound = 2,
    Spell = 3,
    Trap = 4,
    Balance = 5,
    Challenge = 6
}

public enum DeckSection
{
    MainDeck = 1,
    ExtraDeck = 2
}

/// <summary>
/// Cấp viền đồ họa chuẩn Figma (I · ĐỒNG, II · BẠC, III · VÀNG).
/// Chỉ phục vụ nhận diện hình ảnh, tuyệt đối không cộng chỉ số ATK/DEF/LP.
/// </summary>
public enum CardGraphicTier
{
    Bronze = 1,
    Silver = 2,
    Gold = 3
}

public enum BattlePosition
{
    Attack = 1,
    Defense = 2
}

public enum CardZone
{
    MainDeck = 1,
    ExtraDeck = 2,
    Hand = 3,
    FieldMonster = 4,
    FieldSpellTrap = 5,
    Graveyard = 6,
    ChallengePending = 7
}

public enum TurnPhase
{
    Draw = 1,
    Action = 2,
    ChallengePending = 3,
    Battle = 4,
    End = 5,
    Finished = 6,
    DiscardPending = 7
}

public enum MatchMode
{
    QuickMatch = 1,
    PrivateRoom = 2,
    PracticeAiEasy = 3,
    PracticeAiHard = 4
}

public enum MatchStatus
{
    Waiting = 1,
    InProgress = 2,
    Paused = 3,
    Finished = 4
}

public enum RoomStatus
{
    Waiting = 1,
    Ready = 2,
    Playing = 3,
    Completed = 4,
    Expired = 5
}

public enum MatchEndReason
{
    None = 0,
    LifePointsZero = 1,
    DeckOut = 2,
    MatchTimeLimit = 3,
    Surrender = 4,
    DisconnectForfeit = 5
}

public enum PlayerPresenceStatus
{
    Offline = 0,
    Online = 1,
    InQueue = 2,
    InRoom = 3,
    InMatch = 4
}

public enum PlayerRole
{
    Student = 1,
    Teacher = 2
}

public enum GameCommandType
{
    PlayElement = 1,
    ActivateSpell = 2,
    SetTrap = 3,
    ChangePosition = 4,
    SynthesizeCompound = 5,
    Attack = 6,
    ActivateChallenge = 7,
    AnswerChallenge = 8,
    ActivateCardEffect = 9,
    EnterBattlePhase = 10,
    EndTurn = 11,
    Surrender = 12,
    DiscardCard = 13
}
