# Biểu đồ Lớp (UML Class Diagram) & Sơ đồ Thực thể Liên kết (ERD)
## Game Thẻ Bài Chiến Thuật Hóa Học — Mind Duel V3 (`ChemistryCardGame`)

> Toàn bộ biểu đồ dưới đây được trích xuất và đối chiếu trực tiếp từ mã nguồn thực tế **phiên bản V3 (.NET 10)** tại `src/`, `data/*.json` và `GameDbContext.cs` (cập nhật nhiều điểm mới so với bản tài liệu V2.2 cũ như bàn đấu **5×2**, **224 thẻ / 188 hợp chất**, **100 câu hỏi**, pha **`DiscardPending`**, và **5 bảng SQLite** gồm thêm `CustomDecks` và `PlayerUnlockedCards`).

---

## Phần 1: Biểu đồ Lớp UML (Class Diagram)

Kiến trúc hướng đối tượng của dự án tuân theo **Clean Architecture**, trong đó `ChemistryCardGame.Core` là lõi C# thuần (0% phụ thuộc Web/EF/SignalR) và kết nối với `Application`, `Infrastructure`, `WebApi` thông qua các Ports/Interfaces. Biểu đồ lớp được tách thành **3 góc nhìn bổ trợ nhau**:

### 1.1. Biểu đồ Lớp Lõi Thẻ bài, Bộ bài & Trạng thái Trận đấu (Cards, Decks & Match Core)

```mermaid
classDiagram
    direction TB

    class CardDefinition {
        <<abstract>>
        +string CardCode
        +int SourceCardId
        +DeckSection DeckSection
        +CardCategory Category
        +string ChemicalClass
        +string Name
        +string Formula
        +int BaseAtk
        +int BaseDef
        +int StandardQuantity
        +int MaxCopies
        +bool IsInStandardDeck
        +CardGraphicTier GraphicTier
        +CanOccupyMonsterSlot() bool
        +CanOccupySpellTrapSlot() bool
        +CanNormalPlayFromHand() bool
        +CanParticipateInCombat() bool
        +CanBeSynthesisMaterial() bool
        +IsBalanceWildcard() bool
        +OpensChallengeModal() bool
        +ToDto() CardDefinitionDto
    }

    class ElementCard {
        +string ElementSymbol
        +bool IsMetalBeforeHydrogen
        +bool IsValidDiluteAcidTarget
        +bool IsNobleMetalAfterHydrogen
    }

    class CompoundCard {
        +SynthesisRecipe Recipe
    }

    class SpellCard {
        +CanOccupySpellTrapSlot() bool
    }

    class TrapCard {
        +CanOccupySpellTrapSlot() bool
        +GetDefaultPlayedZone() CardZone
    }

    class BalanceCard {
        +bool AllowsUnlimitedAtomCompensation
        +IsBalanceWildcard() bool
    }

    class ChallengeCard {
        +string LinkedQuestionCode
        +int TimeLimitSeconds
        +int RewardLp
        +OpensChallengeModal() bool
    }

    class SynthesisRecipe {
        +string Formula
        +IReadOnlyList~string~ RequiredElements
        +bool IsComplex
        +bool RequiresBalanceCard
        +bool RequiresHeating
        +bool AllowDirectWithoutBalance
        +ToDto() SynthesisFormulaDto
    }

    class ICardFactory {
        <<interface>>
        +Create(RawCardRecord record) CardDefinition
    }

    class CardFactory {
        +Create(RawCardRecord record) CardDefinition
    }

    class DeckEntry {
        +CardDefinition Card
        +int Quantity
    }

    class DeckDefinition {
        +string DeckId
        +string Name
        +string Playstyle
        +bool IsLockedStandard
        +int TotalMainCards
        +int TotalExtraCards
        +MaterializeMainDeck(Guid ownerId) List~CardInstance~
        +MaterializeExtraDeck(Guid ownerId) List~CardInstance~
    }

    class DeckValidator {
        +int RequiredMainCount
        +int RequiredElements
        +int RequiredSpells
        +int RequiredTraps
        +EvaluateBattleDeck(entries) DeckValidationResultDto
        +ValidateStandardDeck(DeckDefinition deck) void
    }

    class DeckShuffler {
        +Shuffle(cards, IRandomProvider random) List~CardInstance~
    }

    class StatModifier {
        +string SourceKey
        +string LabelVi
        +int AtkDelta
        +int DefDelta
        +int RemainingTurns
        +bool AllowStacking
        +TickTurn() bool
    }

    class CardInstance {
        +Guid InstanceId
        +Guid OwnerPlayerId
        +CardDefinition Definition
        +CardZone Zone
        +BattlePosition Position
        +bool IsFaceDown
        +bool HasAttackedThisTurn
        +bool HasChangedPositionThisTurn
        +bool CannotAttackNextTurn
        +int DefenseHitsTaken
        +long AddedToHandOrder
        +GetEffectiveAtk(int bonus) int
        +GetEffectiveDef(int bonus) int
        +AddModifier(StatModifier mod) bool
        +TickEndOfTurnEffects() void
        +ClearRuntimeBoardState() void
    }

    class FieldSlot {
        +int SlotIndex
        +CardInstance Occupant
        +bool IsOccupied
        ~Place(CardInstance card, CardZone zone) void
        ~Clear() CardInstance
    }

    class DuelBoard {
        +int MaxMonsterSlots
        +int MaxSpellTrapSlots
        +PlaceMonster(CardInstance, BattlePosition, int) int
        +RemoveMonster(Guid instanceId) CardInstance
        +PlaceSpellTrap(CardInstance, bool, int) int
        +RemoveSpellTrap(Guid instanceId) CardInstance
        +FindMonster(Guid instanceId) CardInstance
        +FindSpellTrapBySourceId(int sourceCardId) CardInstance
    }

    class LifePointManager {
        +int CurrentLp
        +int MaxLp
        +int MinLp
        +bool IsDepleted
        +ApplyDamage(int amount) int
        +Heal(int amount) int
        +Restore(int exactLp) void
    }

    class PlayerMatchState {
        +Guid PlayerId
        +string DisplayName
        +string RankTier
        +int Rating
        +bool IsAi
        +bool IsConnected
        +CardInstance DedicatedChallengeCard
        +bool ElementPlayedThisTurn
        +bool SpellOrTrapPlayedThisTurn
        +int ChallengesUsedThisMatch
        +int AttacksUsedThisTurn
        +bool HeatingActiveThisTurn
        +DrawTopCard() CardInstance
        +AddCardToHand(CardInstance card) void
        +SendToGraveyard(CardInstance card) void
        +StartNewTurnReset() void
        +GetContextualDefBonus(card, opponent, rules) int
    }

    class TurnManager {
        +int TurnNumber
        +Guid ActivePlayerId
        +Guid FirstPlayerId
        +ITurnPhaseState CurrentState
        +DateTime MatchStartedAtUtc
        +DateTime TurnStartedAtUtc
        +TimeSpan TotalPausedDuration
        +TransitionTo(TurnPhase next) void
        +AdvanceTurn(Guid nextPlayerId, DateTime utcNow) void
        +PauseClock(DateTime utcNow) void
        +ResumeClock(DateTime utcNow) void
        +GetMatchRemainingSeconds(utcNow, rules) int
        +GetTurnRemainingSeconds(utcNow, rules) int
    }

    class ActiveChallengeState {
        +Guid ChallengeInstanceId
        +Guid PlayerId
        +string CorrectDisplayKey
        +DateTime OpenedAtUtc
        +DateTime ExpiresAtUtc
        +bool IsResolved
        +ToClientPrompt(DateTime utcNow) ChallengePromptDto
    }

    class QuestionDefinition {
        +string QuestionCode
        +int SourceIndex
        +string CardTitle
        +string Prompt
        +string CorrectOption
        +string Explanation
        +int TimeLimitSeconds
        +int RewardLp
    }

    class MatchSession {
        +Guid MatchId
        +Guid RoomId
        +MatchMode Mode
        +MatchStatus Status
        +long Version
        +Guid WinnerPlayerId
        +MatchEndReason EndReason
        +bool CanPauseClock
        +GetPlayer(Guid playerId) PlayerMatchState
        +GetOpponent(Guid playerId) PlayerMatchState
        +HasProcessedAction(Guid actionId) bool
        +SetPaused(bool paused, DateTime utcNow) void
        +ToSnapshotFor(viewerId, utcNow, resolver) MatchSnapshotDto
        +ExportSaveState(saveId, ownerId, name, utcNow) MatchSaveStateDto
        +RestoreFromSaveState(save, provider, rules) MatchSession
    }

    %% Inheritance
    CardDefinition <|-- ElementCard
    CardDefinition <|-- CompoundCard
    CardDefinition <|-- SpellCard
    CardDefinition <|-- TrapCard
    CardDefinition <|-- BalanceCard
    CardDefinition <|-- ChallengeCard

    %% Realization & Factory Dependency
    ICardFactory <|.. CardFactory
    CardFactory ..> CardDefinition : creates

    %% Composition & Aggregation (Card / Deck)
    CompoundCard "1" *-- "1" SynthesisRecipe : owns
    DeckDefinition "1" o-- "1..*" DeckEntry : contains
    DeckEntry --> "1" CardDefinition : references
    DeckValidator ..> DeckDefinition : validates
    DeckShuffler ..> CardInstance : shuffles

    %% Composition & Association (Match Runtime)
    CardInstance "1" --> "1" CardDefinition : instantiated from
    CardInstance "1" *-- "0..*" StatModifier : applies
    DuelBoard "1" *-- "5" FieldSlot : MonsterSlots
    DuelBoard "1" *-- "2" FieldSlot : SpellTrapSlots
    FieldSlot "1" o-- "0..1" CardInstance : occupant
    PlayerMatchState "1" *-- "1" LifePointManager : owns
    PlayerMatchState "1" *-- "1" DuelBoard : owns
    PlayerMatchState "1" o-- "0..*" CardInstance : Deck / Hand / Graveyard / Challenge
    MatchSession "1" *-- "2" PlayerMatchState : Player1 & Player2
    MatchSession "1" *-- "1" TurnManager : owns
    MatchSession "1" o-- "0..1" ActiveChallengeState : active challenge
    ActiveChallengeState --> "1" QuestionDefinition : asks
    ActiveChallengeState --> "1" CardInstance : triggered by
```

---

### 1.2. Biểu đồ Lớp Bộ máy Luật chơi & 5 Mẫu thiết kế GoF (RuleEngine, State, Command, Strategy, Observer)

```mermaid
classDiagram
    direction TB

    class RuleEngine {
        -IDeckProvider _deckProvider
        -DeckValidator _deckValidator
        -DeckShuffler _deckShuffler
        -SynthesisResolver _synthesisResolver
        -CombatResolver _combatResolver
        -EffectResolver _effectResolver
        -QuestionResolver _questionResolver
        -IRandomProvider _random
        -IGameEventPublisher _events
        +StartStandardMatch(matchId, roomId, mode, p1, p2, rules) MatchSession
        +ExecuteCommand(MatchSession, IGameCommand, DateTime) bool
        +ProcessTimeouts(MatchSession, DateTime) bool
        +ForceDisconnectForfeit(MatchSession, Guid, DateTime) void
    }

    class SynthesisResolver {
        +ParseChemicalFormula(string formula) Dictionary
        +EvaluateMaterials(actor, materialIds, balanceId, rules) SynthesisCheckResponseDto
        +ValidateAndPlan(actor, recipeCode, materialIds, balanceId, slot, rules) SynthesisPlan
        +ExecuteAtomic(actor, SynthesisPlan, BattlePosition) CardInstance
        +ComputeAvailableSyntheses(actor, rules) IReadOnlyList~SynthesisCandidateDto~
    }

    class CombatResolver {
        +ResolveAttack(attackerOwner, defenderOwner, attackerId, defenderId, turn, rules) CombatOutcome
    }

    class EffectResolver {
        +Register(ICardEffectHandler handler) void
        +HasHandler(string cardCode) bool
        +ExecuteActiveEffect(EffectExecutionContext ctx) EffectExecutionResult
        +ApplyOnElementPlayTriggers(actor, played) List~string~
        +ApplyOnSynthesisTriggers(actor, opponent, compound, hadHeat, rules) tuple
    }

    class QuestionResolver {
        +OpenChallenge(actor, card, question, random, utcNow, rules, onDraw) ActiveChallengeState
        +ResolveAnswer(actor, active, selectedKey, utcNow, rules) ChallengeOutcomeDto
    }

    %% GoF Pattern 1: State (TurnPhase)
    class ITurnPhaseState {
        <<interface>>
        +TurnPhase Phase
        +Allows(GameCommandType cmd) bool
        +EnsureAllowed(GameCommandType cmd) void
    }

    class TurnPhaseStateBase {
        <<abstract>>
        +TurnPhase Phase
        +Allows(GameCommandType cmd) bool
        +EnsureAllowed(GameCommandType cmd) void
    }

    class DrawPhaseState
    class DiscardPendingState
    class ActionPhaseState
    class ChallengePendingState
    class BattlePhaseState
    class FinishedPhaseState

    class TurnPhaseStateFactory {
        +Get(TurnPhase phase) ITurnPhaseState
    }

    %% GoF Pattern 2: Command (13 Commands)
    class IGameCommand {
        <<interface>>
        +Guid ActionId
        +Guid ActorPlayerId
        +GameCommandType CommandType
        +Execute(MatchSession, RuleEngine, DateTime) void
    }

    class GameCommandBase {
        <<abstract>>
        +Guid ActionId
        +Guid ActorPlayerId
        +GameCommandType CommandType
        +Execute(MatchSession, RuleEngine, DateTime) void
    }

    class PlayElementCommand
    class ActivateSpellCommand
    class SetTrapCommand
    class ChangePositionCommand
    class SynthesizeCompoundCommand
    class AttackCommand
    class ActivateChallengeCommand
    class AnswerChallengeCommand
    class ActivateCardEffectCommand
    class DiscardCardCommand
    class EnterBattlePhaseCommand
    class EndTurnCommand
    class SurrenderCommand

    class GameCommandFactory {
        +FromDto(Guid actorId, CommandRequestDto dto) IGameCommand
    }

    %% GoF Pattern 3: Strategy (Card Effects - 8 Handlers)
    class ICardEffectHandler {
        <<interface>>
        +string CardCode
        +Execute(EffectExecutionContext ctx) EffectExecutionResult
    }

    class OxygenBoostEffectHandler
    class SulfurBoostIronEffectHandler
    class HeatingSpellEffectHandler
    class DiluteAcidSpellEffectHandler
    class ElectrolysisSpellEffectHandler
    class LitmusIndicatorSpellEffectHandler
    class NaohNeutralizeEffectHandler
    class ProtectivePaintEffectHandler

    %% GoF Pattern 4: Observer (TV1 <-> TV2 Bridge)
    class IGameEvent {
        <<interface>>
        +Guid EventId
        +Guid MatchId
        +DateTime OccurredAtUtc
        +string EventType
        +string SummaryVi
    }

    class IMatchObserver {
        <<interface>>
        +OnGameEvent(IGameEvent gameEvent) void
    }

    class IGameEventPublisher {
        <<interface>>
        +Subscribe(IMatchObserver observer) void
        +Unsubscribe(IMatchObserver observer) void
        +Publish(IGameEvent gameEvent) void
        +ClearSubscribers() void
    }

    class MatchEventPublisher {
        +int SubscriberCount
        +Subscribe(IMatchObserver observer) void
        +Unsubscribe(IMatchObserver observer) void
        +Publish(IGameEvent gameEvent) void
    }

    %% GoF Pattern 5: Strategy (AI)
    class IAiStrategy {
        <<interface>>
        +string StrategyKey
        +string DisplayNameVi
        +DecideNextAction(MatchSnapshotDto view, IRandomProvider random) CommandRequestDto
    }

    class EasyAiStrategy
    class HardAiStrategy

    %% Relationships
    RuleEngine --> "1" SynthesisResolver
    RuleEngine --> "1" CombatResolver
    RuleEngine --> "1" EffectResolver
    RuleEngine --> "1" QuestionResolver
    RuleEngine --> "1" IGameEventPublisher
    RuleEngine ..> IGameCommand : executes
    RuleEngine ..> ITurnPhaseState : guards via TurnManager

    ITurnPhaseState <|.. TurnPhaseStateBase
    TurnPhaseStateBase <|-- DrawPhaseState
    TurnPhaseStateBase <|-- DiscardPendingState
    TurnPhaseStateBase <|-- ActionPhaseState
    TurnPhaseStateBase <|-- ChallengePendingState
    TurnPhaseStateBase <|-- BattlePhaseState
    TurnPhaseStateBase <|-- FinishedPhaseState
    TurnPhaseStateFactory ..> ITurnPhaseState : returns

    IGameCommand <|.. GameCommandBase
    GameCommandBase <|-- PlayElementCommand
    GameCommandBase <|-- ActivateSpellCommand
    GameCommandBase <|-- SetTrapCommand
    GameCommandBase <|-- ChangePositionCommand
    GameCommandBase <|-- SynthesizeCompoundCommand
    GameCommandBase <|-- AttackCommand
    GameCommandBase <|-- ActivateChallengeCommand
    GameCommandBase <|-- AnswerChallengeCommand
    GameCommandBase <|-- ActivateCardEffectCommand
    GameCommandBase <|-- DiscardCardCommand
    GameCommandBase <|-- EnterBattlePhaseCommand
    GameCommandBase <|-- EndTurnCommand
    GameCommandBase <|-- SurrenderCommand
    GameCommandFactory ..> IGameCommand : builds

    EffectResolver "1" o-- "1..*" ICardEffectHandler : registry
    ICardEffectHandler <|.. OxygenBoostEffectHandler
    ICardEffectHandler <|.. SulfurBoostIronEffectHandler
    ICardEffectHandler <|.. HeatingSpellEffectHandler
    ICardEffectHandler <|.. DiluteAcidSpellEffectHandler
    ICardEffectHandler <|.. ElectrolysisSpellEffectHandler
    ICardEffectHandler <|.. LitmusIndicatorSpellEffectHandler
    ICardEffectHandler <|.. NaohNeutralizeEffectHandler
    ICardEffectHandler <|.. ProtectivePaintEffectHandler

    IGameEventPublisher <|.. MatchEventPublisher
    MatchEventPublisher "1" o-- "0..*" IMatchObserver : notifies
    MatchEventPublisher ..> IGameEvent : publishes

    IAiStrategy <|.. EasyAiStrategy
    IAiStrategy <|.. HardAiStrategy
```

---

### 1.3. Biểu đồ Lớp Người chơi, Phòng đấu, Ghép trận & Kiến trúc Application / Infrastructure

```mermaid
classDiagram
    direction TB

    %% Core - Players & Rooms
    class PlayerAccount {
        +Guid PlayerId
        +string Username
        +string PasswordHash
        +DateTime CreatedAtUtc
        +DateTime LastSeenAtUtc
        +PlayerPresenceStatus PresenceStatus
        +PlayerProfile Profile
        +PlayerRank Rank
        +PlayerStats Stats
        +SetPresence(status, utcNow) void
        +ToProfileDto(balance, unlocked, total) PlayerProfileDto
    }

    class PlayerProfile {
        +string DisplayName
        +string AvatarKey
        +PlayerRole Role
        +string SchoolName
        +string ClassName
        +int BirthYear
        +string ActiveDeckId
        +AudioSettingsDto AudioSettings
        +UpdateProfile(displayName, avatarKey, role, school, className, birthYear) void
        +SetActiveDeck(string deckId) void
        +UpdateAudioSettings(AudioSettingsDto) void
    }

    class PlayerRank {
        +int Rating
        +string RankTier
        +DateTime UpdatedAtUtc
        +ApplyEloMatchResult(oppRating, score, balance, utcNow, matches, winRate) int
    }

    class PlayerStats {
        +int MatchesPlayed
        +int Wins
        +int Losses
        +int Draws
        +int RankedMatchesPlayed
        +int RankedWins
        +int AiMatchesPlayed
        +int CurrentWinStreak
        +int BestWinStreak
        +int ChallengesCorrect
        +int ChallengesTotal
        +RecordMatchOutcome(bool won, MatchMode mode) void
        +RecordChallengeAnswer(bool isCorrect) void
    }

    class RoomCode {
        +string Value
        +Generate(IRandomProvider, BalanceConfig) RoomCode
    }

    class RoomParticipant {
        +Guid PlayerId
        +string DisplayName
        +int Rating
        +string RankTier
        +string SelectedDeckId
        +bool IsHost
        +bool IsReady
        +bool IsConnected
    }

    class MatchRoom {
        +Guid RoomId
        +RoomCode Code
        +RoomStatus Status
        +Guid MatchId
        +int MatchTimeLimitSeconds
        +int TurnTimeLimitSeconds
        +Join(RoomParticipant, DateTime) void
        +SetReady(Guid, bool, DateTime) void
        +UpdateTimeConfig(requesterId, matchSec, turnSec, utcNow) void
        +CanStartMatch(DateTime) bool
        +MarkPlaying(Guid matchId, DateTime) void
        +Leave(Guid playerId) void
    }

    class MatchmakingTicket {
        +Guid PlayerId
        +int Rating
        +DateTime EnqueuedAtUtc
        +ComputeAllowedRange(utcNow, BalanceConfig) int
    }

    class MatchmakingEngine {
        +int QueueCount
        +Enqueue(playerId, name, avatar, rating, tier, utcNow) MatchmakingTicket
        +Cancel(Guid playerId) bool
        +TryMatchPairs(DateTime utcNow) IReadOnlyList~MatchedPair~
    }

    %% Application Services
    class AuthAndProfileService {
        +RegisterAsync(username, password, displayName, role) Task~AuthResponseDto~
        +LoginAsync(username, password) Task~AuthResponseDto~
        +GetProfileAsync(playerId) Task~PlayerProfileDto~
        +UpdateProfileAsync(playerId, displayName, avatarKey) Task~PlayerProfileDto~
        +GetLeaderboardAsync(limit, search, tierGroup) Task
    }

    class DeckAndCollectionService {
        +ValidateDeckEntries(rawEntries) DeckValidationResultDto
        +ListPlayerDecksAsync(playerId) Task
        +CreateOrUpdateCustomDeckAsync(playerId, deckId, req) Task
        +DeleteCustomDeckAsync(playerId, deckId) Task
        +SelectActiveDeckAsync(playerId, deckId) Task~string~
        +ResolvePlayableDeckAsync(playerId, deckId) Task~DeckDefinition~
        +GetCompoundCollectionAsync(playerId) Task~CompoundCollectionDto~
    }

    class RoomAndMatchmakingService {
        +CreatePrivateRoomAsync(hostId, matchSec, turnSec, deckId) Task~RoomSnapshotDto~
        +JoinPrivateRoomAsync(playerId, code, deckId) Task~RoomSnapshotDto~
        +SetReadyAsync(code, playerId, isReady) Task~RoomSnapshotDto~
        +JoinQuickMatchQueueAsync(playerId, deckId, timeCfg) Task~MatchmakingStatusDto~
        +TryMatchQueuePairsAsync() Task
    }

    class MatchOrchestratorService {
        +StartPracticeAiMatchAsync(playerId, mode, deckId, timeCfg) Task~MatchSnapshotDto~
        +StartOnlineMatchFromRoomAsync(MatchRoom, MatchMode) Task~MatchSession~
        +SubmitCommandAsync(matchId, actorId, CommandRequestDto) Task~MatchSnapshotDto~
        +CheckSynthesisMaterialsAsync(matchId, actorId, req) Task~SynthesisCheckResponseDto~
        +SaveMatchAsync(matchId, ownerId, saveName) Task~SavedMatchSummaryDto~
        +LoadSavedMatchAsync(saveId, ownerId) Task~MatchSnapshotDto~
        +TickActiveMatchesAsync() Task
    }

    class AiStrategyFactory {
        +Resolve(MatchMode mode) IAiStrategy
        +Register(string key, IAiStrategy strategy) void
    }

    %% Application Ports
    class IGameDataCatalog {
        <<interface>>
    }
    class IPlayerRepository {
        <<interface>>
    }
    class ICustomDeckRepository {
        <<interface>>
    }
    class IUnlockCollectionRepository {
        <<interface>>
    }
    class IMatchHistoryRepository {
        <<interface>>
    }
    class ISaveStorage {
        <<interface>>
    }
    class IRealtimeMatchNotifier {
        <<interface>>
    }

    %% Infrastructure & Realtime Adapters
    class JsonGameDataCatalog
    class EfPlayerRepository
    class EfCustomDeckRepository
    class EfUnlockCollectionRepository
    class EfMatchHistoryRepository
    class JsonMatchSaveStorage
    class SignalRMatchNotifier
    class GameDbContext

    %% Domain Compositions
    PlayerAccount "1" *-- "1" PlayerProfile : owns
    PlayerAccount "1" *-- "1" PlayerRank : owns
    PlayerAccount "1" *-- "1" PlayerStats : owns
    MatchRoom "1" *-- "1" RoomCode : identified by
    MatchRoom "1" *-- "1..2" RoomParticipant : has
    MatchmakingEngine "1" *-- "0..*" MatchmakingTicket : queues

    %% Application Orchestration
    AuthAndProfileService --> IPlayerRepository
    AuthAndProfileService --> IUnlockCollectionRepository
    AuthAndProfileService --> IGameDataCatalog

    DeckAndCollectionService --> ICustomDeckRepository
    DeckAndCollectionService --> IUnlockCollectionRepository
    DeckAndCollectionService --> IPlayerRepository
    DeckAndCollectionService --> IGameDataCatalog

    RoomAndMatchmakingService --> MatchmakingEngine
    RoomAndMatchmakingService "1" o-- "0..*" MatchRoom : manages
    RoomAndMatchmakingService --> MatchOrchestratorService
    RoomAndMatchmakingService --> IRealtimeMatchNotifier

    MatchOrchestratorService --> IPlayerRepository
    MatchOrchestratorService --> IMatchHistoryRepository
    MatchOrchestratorService --> ISaveStorage
    MatchOrchestratorService --> IUnlockCollectionRepository
    MatchOrchestratorService --> DeckAndCollectionService
    MatchOrchestratorService --> AiStrategyFactory
    MatchOrchestratorService --> IRealtimeMatchNotifier

    %% Infrastructure Realizations
    IGameDataCatalog <|.. JsonGameDataCatalog
    IPlayerRepository <|.. EfPlayerRepository
    ICustomDeckRepository <|.. EfCustomDeckRepository
    IUnlockCollectionRepository <|.. EfUnlockCollectionRepository
    IMatchHistoryRepository <|.. EfMatchHistoryRepository
    ISaveStorage <|.. JsonMatchSaveStorage
    IRealtimeMatchNotifier <|.. SignalRMatchNotifier

    EfPlayerRepository ..> GameDbContext : uses
    EfCustomDeckRepository ..> GameDbContext : uses
    EfUnlockCollectionRepository ..> GameDbContext : uses
    EfMatchHistoryRepository ..> GameDbContext : uses
    JsonMatchSaveStorage ..> GameDbContext : indexes metadata
```

### 1.4. Bảng tổng hợp 6 loại quan hệ UML & Hệ thống Ngoại lệ

| Loại quan hệ UML | Ký hiệu | Ví dụ tiêu biểu trong mã nguồn V3 |
|---|---|---|
| **1. Inheritance (Kế thừa)** | `<\|--` | `CardDefinition` ← `ElementCard`, `CompoundCard`, `SpellCard`, `TrapCard`, `BalanceCard`, `ChallengeCard`; `TurnPhaseStateBase` ← 6 lớp pha lượt; `GameCommandBase` ← 13 lớp lệnh; `ChemistryGameException` ← 8 lớp ngoại lệ nghiệp vụ |
| **2. Realization (Thực thi Interface)** | `<\|..` | `ICardFactory` ← `CardFactory`; `IAiStrategy` ← `EasyAiStrategy`, `HardAiStrategy`; `ICardEffectHandler` ← 8 Effect Handlers; `IGameEventPublisher` ← `MatchEventPublisher`; `ISaveStorage` ← `JsonMatchSaveStorage`; `IMatchObserver` & `IRealtimeMatchNotifier` ← `SignalRMatchNotifier` |
| **3. Composition (Hợp thành — sở hữu vòng đời)** | `*--` | `MatchSession` sở hữu 2 `PlayerMatchState` & 1 `TurnManager`; `PlayerMatchState` sở hữu `LifePointManager` & `DuelBoard`; `DuelBoard` sở hữu **5** ô Monster + **2** ô Spell/Trap (`FieldSlot`); `CompoundCard` sở hữu `SynthesisRecipe`; `CardInstance` sở hữu `StatModifier`; `PlayerAccount` sở hữu `PlayerProfile`, `PlayerRank`, `PlayerStats`; `MatchRoom` sở hữu `RoomCode` & 1–2 `RoomParticipant` |
| **4. Aggregation (Tụ hợp)** | `o--` | `DeckDefinition` gom các `DeckEntry` (trỏ tới `CardDefinition` dùng chung); `EffectResolver` gom các `ICardEffectHandler`; `MatchEventPublisher` gom danh sách `IMatchObserver`; `FieldSlot` chứa tạm `0..1` `CardInstance` |
| **5. Association (Kết hợp)** | `-->` | `CardInstance` → `CardDefinition`; `TurnManager` → `ITurnPhaseState`; `RuleEngine` → `SynthesisResolver`, `CombatResolver`, `EffectResolver`, `QuestionResolver`, `IGameEventPublisher`; `ActiveChallengeState` → `QuestionDefinition` |
| **6. Dependency (Phụ thuộc tạm thời)** | `..>` | `RuleEngine` sử dụng `IGameCommand` qua tham số; `DeckShuffler` dùng `IRandomProvider`; `DeckValidator` kiểm định `DeckDefinition`; `CardFactory` tạo `CardDefinition`; các `Ef*Repository` dùng `IDbContextFactory<GameDbContext>` |

---

## Phần 2: Sơ đồ Thực thể Liên kết (ERD — Entity-Relationship Diagram)

Hệ thống lưu trữ dữ liệu theo kiến trúc **Hybrid Persistence**:
1. **CSDL Quan hệ SQLite (`GameDbContext` — 5 bảng):** `Players`, `CustomDecks`, `PlayerUnlockedCards`, `MatchHistories`, `SavedMatches`.
2. **Kho Danh mục Tĩnh JSON (`data/*.json`, `schemaVersion: "2.2.0"`):** **224 thẻ bài** (36 Main + 188 Hợp chất), **3 bộ bài chuẩn**, **100 câu hỏi THCS**, **11 chủ đề kiến thức**, luật & cân bằng game.
3. **Tệp Lưu Trạng thái Trận đấu JSON (`saves/save_<SaveId>.json`):** lưu trọn vẹn snapshot ván đấu (`MatchSaveStateDto`), liên kết 1–1 với bảng chỉ mục `SavedMatches`.

### 2.1. ERD Thực tế theo Hệ thống Hiện tại (SQLite 5 Bảng + JSON Catalog & Save File)

```mermaid
erDiagram
    PLAYERS {
        uuid PlayerId PK "GUID tài khoản"
        string Username UK "Unique index, max 64, lowercase"
        string PasswordHash "PBKDF2-SHA256 + salt"
        datetime CreatedAtUtc
        datetime LastSeenAtUtc
        int PresenceStatus "Enum PlayerPresenceStatus"
        string DisplayName "max 64"
        string AvatarKey "Preset key / URL / DataURL"
        int Role "1: Student, 2: Teacher"
        string SchoolName "Nullable, riêng tư"
        string ClassName "Nullable, riêng tư"
        int BirthYear "Nullable, riêng tư"
        string ActiveDeckId FK "Trỏ Preset hoặc CustomDeck"
        json AudioSettingsJson "BGM/SFX/Master volume"
        int Rating "Elo mặc định 1000"
        string RankTier "16 bậc: Đồng III -> Giáo Sư"
        datetime RankUpdatedAtUtc
        int MatchesPlayed
        int Wins
        int Losses
        int Draws
        int RankedMatchesPlayed
        int RankedWins
        int RankedLosses
        int RankedDraws
        int AiMatchesPlayed
        int AiWins
        int AiLosses
        int CurrentWinStreak
        int BestWinStreak
        int ChallengesCorrect
        int ChallengesTotal
    }

    CUSTOM_DECKS {
        string DeckId PK "custom_<hex>"
        uuid OwnerPlayerId FK "Index -> Players.PlayerId"
        string Name "max 80"
        json EntriesJson "Mảng CardCode + Quantity (40 lá)"
        datetime UpdatedAtUtc
    }

    PLAYER_UNLOCKED_CARDS {
        int Id PK "AUTOINCREMENT"
        uuid PlayerId FK "UK(PlayerId, CardCode)"
        string CardCode FK "max 32, UK(PlayerId, CardCode)"
        datetime UnlockedAtUtc "Lần đầu tổng hợp thành công"
        int SynthesisCount "Tổng số lần tổng hợp"
    }

    MATCH_HISTORIES {
        uuid MatchId PK "GUID ván đấu"
        int Mode "Enum MatchMode (1..4)"
        uuid Player1Id FK "Index -> Players.PlayerId"
        string Player1Name "Snapshot tên lúc đấu"
        uuid Player2Id FK "Index -> Players hoặc AI GUID"
        string Player2Name "Snapshot tên đối thủ / AI"
        uuid WinnerPlayerId FK "Nullable (Hòa = NULL)"
        string WinnerName "Nullable"
        int EndReason "Enum MatchEndReason"
        int FinalLpP1
        int FinalLpP2
        int TotalTurns
        datetime StartedAtUtc
        datetime EndedAtUtc "Index sắp xếp lịch sử"
        json ActionLogJson "Mảng ActionLogEntryDto"
    }

    SAVED_MATCHES {
        uuid SaveId PK "GUID bản lưu"
        uuid OwnerPlayerId FK "Index -> Players.PlayerId"
        string SaveName
        string SchemaVersion "2.2.0"
        int Mode "Enum MatchMode"
        int TurnNumber
        int ViewerLp
        int OpponentLp
        string FileName UK "save_<SaveId>.json"
        datetime SavedAtUtc
    }

    MATCH_SAVE_FILES {
        string FileName PK "saves/save_<SaveId>.json"
        string SchemaVersion "2.2.0"
        uuid MatchId
        int TurnNumber
        string CurrentPhase
        json Player1State "LP, Hand, Deck, Board 5x2, Grave"
        json Player2State "LP, Hand, Deck, Board 5x2, Grave"
        json UsedQuestionCodes
        json ActionLogs
    }

    CARD_CATALOG {
        string CardCode PK "HC22-001 .. HC22-224 (224 thẻ)"
        int SourceCardId UK "STT chuẩn từ Excel"
        string DeckSection "MainDeck (36) / ExtraDeck (188)"
        string Category "Element/Compound/Spell/Trap/Balance/Challenge"
        string ChemicalClass "Oxit, Axit, Bazơ, Muối, Hữu cơ..."
        string Name
        string Formula
        int BaseAtk
        int BaseDef
        int StandardQuantity
        int MaxCopies
        string GraphicTier "Bronze / Silver / Gold"
        string LinkedQuestionCode FK "Nullable -> QuestionCode"
        string ArtworkPath
    }

    SYNTHESIS_RECIPES {
        string CardCode PK,FK "1-1 với 188 thẻ Compound"
        string Formula
        json ElementCountsJson "Bản đồ Nguyên tố -> Chỉ số"
        boolean IsComplex ">= 3 nguyên tố hoặc chỉ số >= 3"
        boolean RequiresBalanceCard "Cần lá CB-∞"
        boolean RequiresHeating "Cần phép Đun nóng t°"
        boolean AllowDirectWithoutBalance
    }

    PRESET_DECKS {
        string DeckId PK "3 bộ bài chuẩn 40 lá"
        string Name
        string Playstyle
        boolean IsLockedStandard
        json MainDeckEntriesJson "32 Nguyên tố + 5 Phép + 3 Bẫy"
        json ExtraDeckEntriesJson "188 Hợp chất"
    }

    QUESTION_BANK {
        string QuestionCode PK "100 câu hỏi THCS"
        int SourceIndex UK
        string CardTitle
        string Prompt
        json OptionsJson "4 lựa chọn A/B/C/D"
        string CorrectOption "Chỉ giữ ở Server"
        string Explanation
        int TimeLimitSeconds "Mặc định 20s"
        int RewardLp "Mặc định +300 LP"
        string LinkedCardCode FK "Nullable -> CardCode"
    }

    KNOWLEDGE_TOPICS {
        string Id PK "KNOW-01 .. KNOW-11 (11 chủ đề)"
        string Topic "Tên chủ đề Hóa học THCS"
        string CoreKnowledgeVi "Kiến thức cốt lõi"
        string GameApplicationVi "Ứng dụng vào luật thẻ bài"
    }

    %% SQLite Relationships
    PLAYERS ||--o{ CUSTOM_DECKS : "tạo và sở hữu"
    PLAYERS ||--o{ PLAYER_UNLOCKED_CARDS : "mở khóa hợp chất"
    PLAYERS ||--o{ SAVED_MATCHES : "lưu tiến trình trận"
    PLAYERS ||--o{ MATCH_HISTORIES : "tham gia Player1"
    PLAYERS |o--o{ MATCH_HISTORIES : "tham gia Player2 hoặc AI"
    PLAYERS |o--o{ MATCH_HISTORIES : "chiến thắng Winner"

    %% Cross-store Logical Relationships (SQLite <-> JSON)
    SAVED_MATCHES ||..|| MATCH_SAVE_FILES : "ánh xạ FileName 1-1"
    CARD_CATALOG ||..o{ PLAYER_UNLOCKED_CARDS : "được mở khóa (CardCode)"
    CARD_CATALOG ||--o| SYNTHESIS_RECIPES : "có công thức (Compound)"
    CARD_CATALOG |o..o{ QUESTION_BANK : "gắn ngân hàng câu hỏi"
    PRESET_DECKS }o..|{ CARD_CATALOG : "gồm 40 Main + 188 Extra"
    CUSTOM_DECKS }o..|{ CARD_CATALOG : "chọn 40 thẻ (EntriesJson)"
    PLAYERS }o..o| PRESET_DECKS : "chọn ActiveDeckId mặc định"
```

---

### 2.2. ERD Chuẩn hóa Thuần Quan hệ (Mức Khái niệm / Chuẩn 3NF cho Báo cáo CSDL)

```mermaid
erDiagram
    PLAYER {
        uuid PlayerId PK
        string Username UK
        string DisplayName
        int Rating
        string RankTier
        string ActiveDeckId FK
    }

    DECK {
        string DeckId PK
        uuid OwnerPlayerId FK "NULL nếu là Preset hệ thống"
        string Name
        boolean IsPreset
        datetime UpdatedAtUtc
    }

    DECK_CARD {
        string DeckId PK,FK
        string CardCode PK,FK
        string DeckSection "MainDeck / ExtraDeck"
        int Quantity "1..MaxCopies"
    }

    CARD {
        string CardCode PK
        int SourceCardId UK
        string Category
        string ChemicalClass
        string Name
        string Formula
        int BaseAtk
        int BaseDef
        int MaxCopies
    }

    SYNTHESIS_INGREDIENT {
        string CompoundCardCode PK,FK
        string ElementSymbol PK
        int AtomCount
    }

    PLAYER_UNLOCKED_CARD {
        uuid PlayerId PK,FK
        string CardCode PK,FK
        datetime UnlockedAtUtc
        int SynthesisCount
    }

    MATCH {
        uuid MatchId PK
        int Mode
        uuid Player1Id FK
        uuid Player2Id FK
        uuid WinnerPlayerId FK
        int EndReason
        int FinalLpP1
        int FinalLpP2
        int TotalTurns
        datetime StartedAtUtc
        datetime EndedAtUtc
    }

    MATCH_ACTION_LOG {
        uuid MatchId PK,FK
        int SequenceNo PK
        int TurnNumber
        uuid ActorPlayerId FK
        string ActionType
        string SummaryVi
        datetime TimestampUtc
    }

    SAVED_MATCH {
        uuid SaveId PK
        uuid OwnerPlayerId FK
        uuid MatchId "GUID ván đang chơi (chưa nhất thiết ở MATCH)"
        string SaveName
        int TurnNumber
        string FileName UK
        datetime SavedAtUtc
    }

    QUESTION {
        string QuestionCode PK
        string Prompt
        string CorrectOption
        int RewardLp
        int TimeLimitSeconds
        string LinkedCardCode FK
    }

    PLAYER ||--o{ DECK : "sở hữu (0..N)"
    DECK ||--|{ DECK_CARD : "chứa (40 Main + 188 Extra)"
    CARD ||--o{ DECK_CARD : "xuất hiện trong"
    CARD ||--o{ SYNTHESIS_INGREDIENT : "cấu tạo từ nguyên tố"
    PLAYER ||--o{ PLAYER_UNLOCKED_CARD : "sưu tập"
    CARD ||--o{ PLAYER_UNLOCKED_CARD : "được mở khóa"
    PLAYER |o--o{ MATCH : "đấu P1 / P2 / Winner"
    MATCH ||--|{ MATCH_ACTION_LOG : "ghi nhận lịch sử nước đi"
    PLAYER ||--o{ SAVED_MATCH : "tạo bản lưu"
    CARD |o--o{ QUESTION : "liên kết câu hỏi"
```

---

## Phần 3: Ghi chú Kỹ thuật & Đối chiếu Mã nguồn

- **Khóa ngoại logic (Index) trong SQLite (`src/ChemistryCardGame.Infrastructure/Persistence/GameDbContext.cs`):**
  - `Players`: `PK(PlayerId)`, `UNIQUE(Username)`
  - `CustomDecks`: `PK(DeckId)`, `IX(OwnerPlayerId)`
  - `PlayerUnlockedCards`: `PK(Id)`, `UNIQUE(PlayerId, CardCode)`
  - `MatchHistories`: `PK(MatchId)`, `IX(Player1Id)`, `IX(Player2Id)`, `IX(EndedAtUtc)` — không đặt ràng buộc FK cứng cho `Player2Id` vì chế độ luyện AI lưu GUID ảo của máy (`11111111-1111-1111-1111-111111111101` / `...1102`).
  - `SavedMatches`: `PK(SaveId)`, `IX(OwnerPlayerId)` — liên kết 1–1 tới tệp `saves/save_<SaveId>.json`.
