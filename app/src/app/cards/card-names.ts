import { GameType } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

type SuitCode = keyof typeof TEXTS.cards.suits;
type RankCode = keyof typeof TEXTS.cards.ranks;

const SUITS: Record<SuitCode, GameType> = { hearts: 'Hearts', spades: 'Spades', diamonds: 'Diamonds', clubs: 'Clubs' };

/** All 36 cards by the names their pictures have: `hearts-queen`. */
export const CARD_CODES: string[] = Object.keys(SUITS).flatMap((suit: string) =>
  Object.keys(TEXTS.cards.ranks).map((rank: string) => `${suit}-${rank}`),
);

/** What stands in the corner of a card. */
export interface Corner {
  readonly rank: string;
  readonly suit: GameType;
}

/** `hearts-queen` → „Herz Dame" */
export function cardName(code: string): string {
  const [suit, rank] = partsOf(code);

  return fill('{suit} {rank}', { suit: TEXTS.cards.suits[suit], rank: TEXTS.cards.ranks[rank] });
}

/** `hearts-queen` → D and a heart */
export function cornerOf(code: string): Corner {
  const [suit, rank] = partsOf(code);

  return { rank: TEXTS.cards.corners[rank], suit: SUITS[suit] };
}

function partsOf(code: string): [SuitCode, RankCode] {
  return code.split('-') as [SuitCode, RankCode];
}
