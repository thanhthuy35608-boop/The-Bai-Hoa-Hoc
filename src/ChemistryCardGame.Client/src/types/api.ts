export type CardCategory = 'Element' | 'Compound' | 'Spell' | 'Trap' | 'Balance' | 'Challenge';
export type DeckSection = 'MainDeck' | 'ExtraDeck';
export type CardGraphicTier = 'Bronze' | 'Silver' | 'Gold';
export type BattlePosition = 'Attack' | 'Defense';
export type TurnPhase = 'Draw' | 'Action' | 'ChallengePending' | 'Battle' | 'End' | 'Finished' | 'DiscardPending';
export type MatchMode = 'QuickMatch' | 'PrivateRoom' | 'PracticeAiEasy' | 'PracticeAiHard';
export type MatchStatus = 'Waiting' | 'InProgress' | 'Paused' | 'Finished';
export type RoomStatus = 'Waiting' | 'Ready' | 'Playing' | 'Completed' | 'Expired';
export type PlayerRole = 'Student' | 'Teacher';

export type GameCommandType =
  | 'PlayElement'
  | 'ActivateSpell'
  | 'SetTrap'
  | 'ChangePosition'
  | 'SynthesizeCompound'
  | 'Attack'
  | 'ActivateChallenge'
  | 'AnswerChallenge'
  | 'ActivateCardEffect'
  | 'EnterBattlePhase'
  | 'EndTurn'
  | 'Surrender'
  | 'DiscardCard';

export interface SynthesisFormulaDto {
  formula: string;
  elementCounts: Record<string, number>;
  requiredElements: string[];
  isComplex: boolean;
  requiresBalanceCard: boolean;
  requiresHeating: boolean;
  allowDirectWithoutBalance?: boolean;
}

export interface CardDefinitionDto {
  cardCode: string;
  sourceCardId: number;
  deckSection: DeckSection;
  category: CardCategory;
  categoryLabelVi: string;
  chemicalClass: string;
  name: string;
  formula: string;
  baseAtk: number;
  baseDef: number;
  standardQuantity: number;
  maxCopies: number;
  isInStandardDeck: boolean;
  graphicTier: CardGraphicTier;
  effectText: string;
  knowledgeText: string;
  topic: string;
  safetyNote: string;
  linkedQuestionCode?: string | null;
  synthesis?: SynthesisFormulaDto | null;
  artworkPath: string;
}

export interface DeckEntryDto {
  cardCode: string;
  sourceCardId: number;
  name: string;
  category: CardCategory;
  quantity: number;
}

export interface DeckPresetDto {
  deckId: string;
  name: string;
  description: string;
  playstyle: string;
  mainDeckSize: number;
  mainDeckBreakdown: Record<string, number>;
  mainDeckEntries: DeckEntryDto[];
}

export interface StandardDeckDto {
  deckId: string;
  name: string;
  isLockedStandard: boolean;
  mainDeckSize: number;
  extraDeckSize: number;
  mainDeckBreakdown: Record<string, number>;
  mainDeckEntries: DeckEntryDto[];
  extraDeckEntries: DeckEntryDto[];
  presetDecks?: DeckPresetDto[];
}

export interface CustomDeckEntryRequest {
  cardCode: string;
  quantity: number;
}

export interface SaveCustomDeckRequest {
  name: string;
  entries: CustomDeckEntryRequest[];
}

export interface DeckValidationResultDto {
  isValid: boolean;
  totalCards: number;
  elementCount: number;
  spellCount: number;
  trapCount: number;
  invalidCategoryCount: number;
  errors: string[];
}

export interface CustomDeckDto {
  deckId: string;
  name: string;
  isPreset: boolean;
  isSelected: boolean;
  description?: string | null;
  playstyle?: string | null;
  validation: DeckValidationResultDto;
  entries: DeckEntryDto[];
  updatedAtUtc: string;
}

export interface CompoundCollectionItemDto {
  cardCode: string;
  sourceCardId: number;
  isUnlocked: boolean;
  unlockedAtUtc?: string | null;
  synthesisCount: number;
  card?: CardDefinitionDto | null;
}

export interface CompoundCollectionDto {
  unlockedCount: number;
  totalCompounds: number;
  items: CompoundCollectionItemDto[];
}

export interface KnowledgeTopicDto {
  id: string;
  topic: string;
  coreKnowledgeVi: string;
  gameApplicationVi: string;
}

export interface AudioSettingsDto {
  bgmEnabled: boolean;
  sfxEnabled: boolean;
  bgmVolume: number;
  sfxVolume: number;
  masterVolume: number;
  masterMuted: boolean;
}

export interface PlayerProfileDto {
  playerId: string;
  username: string;
  displayName: string;
  avatarKey: string;
  rating: number;
  rankTier: string;
  matchesPlayed: number;
  wins: number;
  losses: number;
  draws: number;
  challengesCorrect: number;
  challengesTotal: number;
  audioSettings: AudioSettingsDto;
  role: PlayerRole;
  schoolName?: string | null;
  className?: string | null;
  birthYear?: number | null;
  activeDeckId: string;
  rankedMatchesPlayed: number;
  rankedWins: number;
  rankedLosses: number;
  rankedDraws: number;
  aiMatchesPlayed: number;
  aiWins: number;
  aiLosses: number;
  currentWinStreak: number;
  bestWinStreak: number;
  unlockedCompoundCount: number;
  totalCompoundCount: number;
  rankIcon: string;
  rankColorHex: string;
  nextRankName?: string | null;
  nextRankMinRating?: number | null;
}

export interface AuthResponseDto {
  token: string;
  expiresAtUtc: string;
  profile: PlayerProfileDto;
}

export interface LeaderboardEntryDto {
  position: number;
  playerId: string;
  displayName: string;
  avatarKey: string;
  rating: number;
  rankTier: string;
  matchesPlayed: number;
  wins: number;
  losses: number;
  draws: number;
  winRate: number;
  currentWinStreak: number;
  rankIcon: string;
  rankColorHex: string;
  nextRankName?: string | null;
  nextRankMinRating?: number | null;
  rankedMatchesPlayed: number;
}

export interface RoomPlayerDto {
  playerId: string;
  displayName: string;
  avatarKey: string;
  rating: number;
  rankTier: string;
  isHost: boolean;
  isReady: boolean;
  isConnected: boolean;
  selectedDeckId: string;
}

export interface RoomSnapshotDto {
  roomId: string;
  roomCode: string;
  status: RoomStatus;
  createdAtUtc: string;
  expiresAtUtc: string;
  matchId?: string | null;
  players: RoomPlayerDto[];
  matchTimeLimitSeconds: number;
  turnTimeLimitSeconds: number;
}

export interface MatchmakingStatusDto {
  inQueue: boolean;
  waitSeconds: number;
  currentSearchRange: number;
  matchedRoomId?: string | null;
  matchedRoomCode?: string | null;
  matchedMatchId?: string | null;
}

export interface ActiveMatchResumeDto {
  matchId: string;
  mode: MatchMode;
  opponentName: string;
  opponentRankTier: string;
  turnNumber: number;
  viewerLp: number;
  opponentLp: number;
  isYourTurn: boolean;
  opponentConnected: boolean;
  reconnectGraceSeconds: number;
  startedAtUtc: string;
}

export interface CardInstanceViewDto {
  instanceId: string;
  cardCode: string;
  sourceCardId: number;
  name: string;
  formula: string;
  category: CardCategory;
  graphicTier: CardGraphicTier;
  baseAtk: number;
  baseDef: number;
  effectiveAtk: number;
  effectiveDef: number;
  position: BattlePosition;
  isFaceDown: boolean;
  hasAttackedThisTurn: boolean;
  hasChangedPositionThisTurn: boolean;
  cannotAttackNextTurn: boolean;
  isProtectedFromHeat: boolean;
  isProtectedFromAcid: boolean;
  isProtectedFromCorrosion: boolean;
  artworkPath: string;
  activeModifiers: string[];
  chemicalClass: string;
  categoryLabelVi: string;
  defenseHitsTaken?: number;
}

export interface FieldSlotViewDto {
  slotIndex: number;
  card?: CardInstanceViewDto | null;
}

export interface ChallengeOptionViewDto {
  displayKey: string;
  text: string;
}

export interface ChallengePromptDto {
  challengeInstanceId: string;
  questionCode: string;
  cardTitle: string;
  prompt: string;
  shuffledOptions: ChallengeOptionViewDto[];
  expiresAtUtc: string;
  remainingSeconds: number;
  rewardLp: number;
}

export interface ChallengeOutcomeDto {
  questionCode: string;
  selectedDisplayKey: string;
  isCorrect: boolean;
  timedOut: boolean;
  rewardedLp: number;
  correctDisplayKey: string;
  correctText: string;
  explanation: string;
}

export interface SynthesisCandidateDto {
  recipeCardCode: string;
  name: string;
  formula: string;
  baseAtk: number;
  baseDef: number;
  remainingCopies: number;
  isComplex: boolean;
  requiresBalanceCard: boolean;
  requiresHeating: boolean;
  canSynthesizeNow: boolean;
  unavailableReason?: string | null;
  requiredElements: string[];
  artworkPath: string;
  chemicalClass: string;
  effectText: string;
}

export interface SynthesisCheckResponseDto {
  canSynthesize: boolean;
  selectedElementSymbols: string[];
  hasBalanceSelected: boolean;
  validMatches: SynthesisCandidateDto[];
  blockedMatches: SynthesisCandidateDto[];
  errorMessage?: string | null;
}

export interface PlayerMatchViewDto {
  playerId: string;
  displayName: string;
  avatarKey: string;
  rankTier: string;
  rating: number;
  isAi: boolean;
  isConnected: boolean;
  lifePoints: number;
  maxLifePoints: number;
  mainDeckCount: number;
  extraDeckCount: number;
  handCount: number;
  challengesUsedThisMatch: number;
  challengesUsedThisTurn: number;
  maxChallengesPerMatch: number;
  challengesRemaining: number;
  attacksUsedThisTurn: number;
  elementPlayedThisTurn: boolean;
  spellOrTrapPlayedThisTurn: boolean;
  heatingActiveThisTurn: boolean;
  neutralizeProtectionThisTurn: boolean;
  hand: CardInstanceViewDto[];
  dedicatedChallengeCard?: CardInstanceViewDto | null;
  monsterSlots: FieldSlotViewDto[];
  spellTrapSlots: FieldSlotViewDto[];
  graveyard: CardInstanceViewDto[];
  extraDeck: CardInstanceViewDto[];
}

export interface CombatClashCardDto {
  instanceId?: string | null;
  cardCode: string;
  name: string;
  formula: string;
  category: CardCategory;
  effectiveStat: number;
  statLabel: string;
  artworkPath: string;
  isPlayerAvatar: boolean;
}

export interface CombatClashDto {
  eventId: number;
  turnNumber: number;
  attackerPlayerId: string;
  attackerPlayerName: string;
  defenderPlayerId: string;
  defenderPlayerName: string;
  isDirectAttack: boolean;
  attackerCard: CombatClashCardDto;
  defenderCard: CombatClashCardDto;
  damageToDefenderLp: number;
  damageToAttackerLp: number;
  defenderRemainingLp: number;
  attackerRemainingLp: number;
  attackerDestroyed: boolean;
  defenderDestroyed: boolean;
  headlineVi: string;
  summaryVi: string;
  occurredAtUtc: string;
}

export interface EffectVisualDto {
  eventId: number;
  effectKind: string;
  cardCode: string;
  cardName: string;
  formula: string;
  actorPlayerId: string;
  targetPlayerId?: string | null;
  sourceSlotIndex?: number | null;
  targetSlotIndex?: number | null;
  headlineVi: string;
  detailVi: string;
  statDeltaText?: string | null;
  occurredAtUtc: string;
}

export interface ActionLogEntryDto {
  sequenceNumber: number;
  turnNumber: number;
  actorPlayerId: string;
  actorName: string;
  actionType: string;
  summaryVi: string;
  timestampUtc: string;
}

export interface MatchSnapshotDto {
  matchId: string;
  roomId?: string | null;
  version: number;
  mode: MatchMode;
  status: MatchStatus;
  turnNumber: number;
  currentPhase: TurnPhase;
  activePlayerId: string;
  firstPlayerId: string;
  matchRemainingSeconds: number;
  turnRemainingSeconds: number;
  canPauseClock: boolean;
  winnerPlayerId?: string | null;
  endReason: string;
  endReasonVi?: string | null;
  viewer: PlayerMatchViewDto;
  opponent: PlayerMatchViewDto;
  activeChallenge?: ChallengePromptDto | null;
  lastChallengeOutcome?: ChallengeOutcomeDto | null;
  lastCombatClash?: CombatClashDto | null;
  aiAttackPending: boolean;
  aiAttackDelaySeconds: number;
  availableSyntheses: SynthesisCandidateDto[];
  recentLogs: ActionLogEntryDto[];
  matchTimeLimitSeconds: number;
  turnTimeLimitSeconds: number;
  isUnlimitedMatchTime: boolean;
  allowSynthesisHints: boolean;
  handLimit: number;
  excessHandCount: number;
  suggestedDiscardCardInstanceId?: string | null;
  lastEffectVisual?: EffectVisualDto | null;
  newlyUnlockedCardCodes: string[];
  opponentReconnectRemainingSeconds?: number | null;
  pendingEndTurnAfterDiscard?: boolean;
}

export interface CommandRequestDto {
  actionId?: string;
  commandType: GameCommandType;
  cardInstanceId?: string | null;
  targetCardInstanceId?: string | null;
  recipeCardCode?: string | null;
  materialInstanceIds?: string[] | null;
  balanceCardInstanceId?: string | null;
  preferredPosition?: BattlePosition;
  fieldSlotIndex?: number | null;
  selectedOptionKey?: string | null;
}

export interface MatchHistoryEntryDto {
  matchId: string;
  mode: MatchMode;
  player1Id: string;
  player1Name: string;
  player2Id: string;
  player2Name: string;
  winnerPlayerId?: string | null;
  winnerName?: string | null;
  endReason: string;
  finalLpP1: number;
  finalLpP2: number;
  totalTurns: number;
  startedAtUtc: string;
  endedAtUtc: string;
}

export interface SavedMatchSummaryDto {
  saveId: string;
  saveName: string;
  schemaVersion: string;
  mode: MatchMode;
  turnNumber: number;
  viewerLp: number;
  opponentLp: number;
  savedAtUtc: string;
}
