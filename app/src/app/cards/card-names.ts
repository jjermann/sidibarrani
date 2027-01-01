import { DeckSuits, GameType } from '../api/types';
import { fill } from '../texts/fill';
import { CARD_NAMES, TEXTS } from '../texts/texts';

/** What suits and cards are called with one kind of suits. `Suits` has those of the chosen deck. */
export type CardNames = (typeof CARD_NAMES)[DeckSuits];

type SuitCode = 'hearts' | 'spades' | 'diamonds' | 'clubs';
type RankCode = keyof CardNames['ranks'];

const SUITS: Record<SuitCode, GameType> = { hearts: 'Hearts', spades: 'Spades', diamonds: 'Diamonds', clubs: 'Clubs' };
const RANKS: RankCode[] = ['6', '7', '8', '9', '10', 'jack', 'queen', 'king', 'ace'];

/** All 36 cards by the names their pictures have: `hearts-queen`. */
export const CARD_CODES: string[] = Object.keys(SUITS).flatMap((suit: string) => RANKS.map((rank: RankCode) => `${suit}-${rank}`));

/** What stands in the corner of a card. */
export interface Corner {
  readonly rank: string;
  readonly suit: GameType;
}

/** `hearts-queen` → „Herz Dame" or „Rosen Ober" */
export function cardName(code: string, names: CardNames): string {
  const [suit, rank] = partsOf(code);

  return fill(TEXTS.cards.name, { suit: names.types[SUITS[suit]], rank: names.ranks[rank] });
}

/** `hearts-queen` → D or O, and the suit */
export function cornerOf(code: string, names: CardNames): Corner {
  const [suit, rank] = partsOf(code);

  return { rank: names.corners[rank], suit: SUITS[suit] };
}

function partsOf(code: string): [SuitCode, RankCode] {
  return code.split('-') as [SuitCode, RankCode];
}
