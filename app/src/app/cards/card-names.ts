import { TEXTS } from '../texts/texts';
import { fill } from '../texts/fill';

type SuitCode = keyof typeof TEXTS.cards.suits;
type RankCode = keyof typeof TEXTS.cards.ranks;

/** `hearts-queen` → „Herz Dame" */
export function cardName(code: string): string {
  const [suit, rank] = code.split('-') as [SuitCode, RankCode];

  return fill('{suit} {rank}', { suit: TEXTS.cards.suits[suit], rank: TEXTS.cards.ranks[rank] });
}
