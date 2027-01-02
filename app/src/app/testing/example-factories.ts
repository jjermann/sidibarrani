import {
  Bid,
  BidChoice,
  ContractScreen,
  CountScreen,
  Deck,
  GameType,
  HandCard,
  Pace,
  Place,
  ResultScreen,
  RoomScreen,
  RuleCatalog,
  RuleSet,
  SeatScreen,
  TableScreen,
  TrickCard,
} from '../api/types';

/**
 * One `createExample<Type>` per screen of the server: a small valid example, adjusted by the overrides. Parents fill their
 * children with the same factories, so a spec states only what it is about.
 */
export function createExampleRoom(overrides: Partial<RoomScreen> = {}): RoomScreen {
  return {
    code: 'ABC234',
    isShared: true,
    isListed: false,
    rules: createExampleRules(),
    preset: 'House',
    rulesBy: null,
    hasNewRules: false,
    pace: createExamplePace(),
    countAlongBy: null,
    isPlaying: false,
    isSeated: true,
    isReady: false,
    canSetUp: true,
    canGetReady: true,
    canInvite: true,
    waitingFor: [],
    seats: [
      createExampleSeat({ seat: 0, place: 'Me', name: 'Anna', isFree: false, isMe: true }),
      createExampleSeat({ seat: 1, place: 'Right', name: 'Trudi' }),
      createExampleSeat({ seat: 2, place: 'Partner', name: 'Ueli' }),
      createExampleSeat({ seat: 3, place: 'Left', name: 'Heidi' }),
    ],
    table: null,
    ...overrides,
  };
}

/** What every table begins with. */
export function createExamplePace(overrides: Partial<Pace> = {}): Pace {
  return { speed: 'Normal', clearByHand: true, countAlong: false, ...overrides };
}

/** The example room with one seat changed. */
export function createExampleRoomWith(place: Place, seat: Partial<SeatScreen>, overrides: Partial<RoomScreen> = {}): RoomScreen {
  const room: RoomScreen = createExampleRoom(overrides);

  return { ...room, seats: room.seats.map((other: SeatScreen) => (other.place === place ? { ...other, ...seat } : other)) };
}

/** A free seat on the right, where an AI plays, unless said otherwise. */
export function createExampleSeat(overrides: Partial<SeatScreen> = {}): SeatScreen {
  return {
    seat: 1,
    place: 'Right',
    isFree: true,
    name: 'Trudi',
    isMe: false,
    isPresent: true,
    isReady: false,
    hasStandIn: false,
    isNew: false,
    isAsked: false,
    level: 'Strong',
    lastCall: null,
    lastBid: null,
    playsFirst: false,
    canSit: false,
    isLeftByMe: false,
    canClear: false,
    canStandIn: false,
    ...overrides,
  };
}

/** The own turn at the start of the bidding. */
export function createExampleTable(overrides: Partial<TableScreen> = {}): TableScreen {
  return {
    score: { us: 0, them: 0 },
    target: 200,
    moment: 0,
    question: 'Speak',
    isMyTurn: true,
    millisecondsLeft: null,
    contract: null,
    count: null,
    hand: [createExampleHandCard('hearts-6'), createExampleHandCard('spades-ace')],
    trick: [],
    isTrickFull: false,
    lastTrick: [],
    pass: 36,
    nothing: null,
    sidi: null,
    barrani: null,
    bids: createExampleBids(),
    result: null,
    ...overrides,
  };
}

/** The own turn while cards are played: every card of the hand may be played. */
export function createExamplePlay(overrides: Partial<TableScreen> = {}): TableScreen {
  return createExampleTable({
    question: 'PlayCard',
    moment: 1,
    pass: null,
    bids: null,
    contract: createExampleContract(),
    hand: [createExampleHandCard('hearts-6', 0), createExampleHandCard('spades-ace', 17)],
    ...overrides,
  });
}

export function createExampleHandCard(card: string, answer: number | null = null): HandCard {
  return { card, answer };
}

/** Trudi plays for 90 points in diamonds. */
export function createExampleContract(overrides: Partial<ContractScreen> = {}): ContractScreen {
  return { bid: createExampleBid(), by: 'Right', doubled: 'None', doubledBy: null, ...overrides };
}

/** In the middle of the tricks of a table that counts along: both can still happen. */
export function createExampleCount(overrides: Partial<CountScreen> = {}): CountScreen {
  return { cardPoints: { us: 43, them: 12 }, trumpsLeft: 4, isMade: null, ...overrides };
}

export function createExampleBid(overrides: Partial<Bid> = {}): Bid {
  return { points: 90, type: 'Diamonds', ...overrides };
}

const TYPES: GameType[] = ['Hearts', 'Spades', 'Diamonds', 'Clubs', 'Obenabe', 'Undenufe'];

/** The bids from a number of points on, in tens. The answer `1002` is 100 points in the third game type. */
export function createExampleBids(points: number[] = [40, 50, 60], startWith: GameType = 'Spades'): BidChoice {
  return {
    startWith,
    steps: points.map((step: number) => ({
      points: step,
      types: TYPES.map((type: GameType, index: number) => ({ type, answer: step * 10 + index })),
    })),
  };
}

/** Four cards from all sides; the winner is the one on the given place. */
export function createExampleTrick(winner: Place = 'Left'): TrickCard[] {
  const cards: [string, Place][] = [
    ['hearts-10', 'Me'],
    ['hearts-7', 'Right'],
    ['hearts-king', 'Partner'],
    ['hearts-ace', 'Left'],
  ];

  return cards.map(([card, place]: [string, Place]) => ({ card, place, isWinning: place === winner }));
}

/** The others have made 90 points with 92, counted in tens. */
export function createExampleResult(overrides: Partial<ResultScreen> = {}): ResultScreen {
  return {
    isMade: true,
    isRoundWon: false,
    lines: [
      { kind: 'CardPoints', points: { us: 65, them: 92 } },
      { kind: 'InTens', points: { us: 7, them: 9 } },
      { kind: 'Bid', points: { us: 0, them: 9 } },
    ],
    written: { us: 7, them: 18 },
    hasWon: null,
    ...overrides,
  };
}

export function createExampleDeck(overrides: Partial<Deck> = {}): Deck {
  return {
    key: 'french-jass',
    name: 'Französische Jasskarten',
    origin: 'Für diese App gemacht.',
    licence: 'Eigene Bilder.',
    suits: 'French',
    ...overrides,
  };
}

/** A deck with Rosen, Schilten, Schellen and Eicheln. */
export function createExampleSwissDeck(): Deck {
  return createExampleDeck({ key: 'swiss-hasle', name: 'Deutschschweizer Karten', suits: 'Swiss' });
}

/** One setting of each kind: a number, a choice and a switch. */
export function createExampleCatalog(): RuleCatalog {
  return {
    house: createExampleRules(),
    published: createExampleRules({ counting: 'Points', multiplies: 'BidOnly' }),
    settings: [
      { key: 'bidStep', group: 'Bidding', isNumber: true, options: ['5', '10'] },
      { key: 'noTrumpGames', group: 'Bidding', isNumber: false, options: [] },
      { key: 'counting', group: 'Scoring', isNumber: false, options: ['Tens', 'Points'] },
    ],
  };
}

/** The house rules. */
export function createExampleRules(overrides: Partial<RuleSet> = {}): RuleSet {
  return {
    lowestBid: 40,
    bidStep: 10,
    noTrumpGames: true,
    bid157: true,
    matchBonus: true,
    general: 'Always',
    afterPassing: 'MayBidAgain',
    nobodyBids: 'NextSeatOpens',
    doubling: 'SidiAndBarrani',
    sidiChance: 'UntilOwnPass',
    firstCard: 'Opener',
    undertrumping: 'OnlyWithNothingElse',
    elevenInUndenufe: 'Six',
    counting: 'Tens',
    multiplies: 'WholeResult',
    biddersKeepPointsWhenFailed: false,
    othersKeepPointsAfterBarrani: false,
    target: 2000,
    bothReachTarget: 'RoundWinner',
    ...overrides,
  };
}
