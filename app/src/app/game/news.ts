import { Doubling, Place, RoomScreen, SeatScreen, TableScreen } from '../api/types';
import { Sound } from '../shared/sounds';

/** What everybody has to notice: a Sidi or Barrani, or what is played once the bidding is over. */
export interface Announcement {
  readonly by: Place;
  /** What was called, or null when the bidding is over. */
  readonly call: Exclude<Doubling, 'None'> | null;
}

/** Read from two views in a row, so that nothing is announced to somebody who only opens the page. */
export function announcementOf(before: TableScreen, after: TableScreen): Announcement | null {
  if (after.contract === null) {
    return null;
  }

  const { by, doubled, doubledBy } = after.contract;

  if (doubledBy !== null && doubled !== 'None' && doubled !== before.contract?.doubled) {
    return { by: doubledBy, call: doubled };
  }

  return isBidding(before) && !isBidding(after) ? { by, call: null } : null;
}

/** The sounds for what has happened between two views. */
export function soundsOf(before: RoomScreen, after: RoomScreen): Sound[] {
  const earlier: TableScreen | null = before.table;
  const now: TableScreen | null = after.table;

  if (earlier === null || now === null) {
    return [];
  }

  const isDoubled: boolean = (announcementOf(earlier, now)?.call ?? null) !== null;
  const happened: [boolean, Sound][] = [
    [earlier.isTrickFull && !now.isTrickFull, 'clear'],
    [now.trick.length > 0 && now.trick.at(-1)?.card !== earlier.trick.at(-1)?.card, 'card'],
    [isDoubled, 'double'],
    [!isDoubled && numberOfCalls(after) > numberOfCalls(before), 'call'],
    [now.isMyTurn && !earlier.isMyTurn, 'turn'],
  ];

  return happened.filter(([hasHappened]: [boolean, Sound]) => hasHappened).map(([, sound]: [boolean, Sound]) => sound);
}

function isBidding(table: TableScreen): boolean {
  return table.question !== 'PlayCard' && table.question !== 'None';
}

function numberOfCalls(room: RoomScreen): number {
  return Math.max(...room.seats.map((seat: SeatScreen) => seat.lastCall?.number ?? 0));
}
