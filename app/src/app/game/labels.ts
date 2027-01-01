import { Bid } from '../api/types';
import { CardNames } from '../cards/card-names';
import { TEXTS } from '../texts/texts';

/** Points that have a name of their own. */
const NAMED_POINTS: Record<number, string> = { 257: TEXTS.calls.match, 500: TEXTS.calls.general };

/** `90 Herz`, `Match Eicheln`: a bid in words, for whoever does not see the drawn symbol. */
export function bidLabel(bid: Bid, names: CardNames): string {
  return `${pointsLabel(bid.points)} ${names.types[bid.type]}`;
}

export function pointsLabel(points: number): string {
  return pointsName(points) ?? String(points);
}

/** `Match` for 257, `General` for 500, otherwise null. */
export function pointsName(points: number): string | null {
  return NAMED_POINTS[points] ?? null;
}
