import { Place, SeatScreen } from './api/types';
import { TEXTS } from './texts/texts';

/** The part of a class name that says where somebody sits. */
export const PLACE_CLASSES: Record<Place, string> = { Me: 'me', Right: 'right', Partner: 'partner', Left: 'left' };

export function seatName(seat: SeatScreen): string {
  return seat.name ?? TEXTS.setup.free;
}
