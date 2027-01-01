import { AiLevel, Place } from './api/types';

/** The part of a class name that says where somebody sits. */
export const PLACE_CLASSES: Record<Place, string> = { Me: 'me', Right: 'right', Partner: 'partner', Left: 'left' };

/** How well all of these AIs play, or null if they differ. */
export function levelOfAll(levels: AiLevel[]): AiLevel | null {
  return levels.find((level: AiLevel) => levels.every((other: AiLevel) => other === level)) ?? null;
}
