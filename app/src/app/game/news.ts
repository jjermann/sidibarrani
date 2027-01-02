import { Bid, Doubling, Place, ResultScreen, RoomScreen, SeatScreen, TableScreen, TrickCard } from '../api/types';
import { cardName, CardNames } from '../cards/card-names';
import { Sound } from '../shared/sounds';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { bidLabel } from './labels';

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

/** Who has come or gone between two views, in words. Whoever only changes the seat has done neither. */
export function visitsOf(before: RoomScreen, after: RoomScreen): string[] {
  const earlier: string[] = othersAt(before);
  const now: string[] = othersAt(after);
  const times = (name: string, names: string[]): number => names.filter((other: string) => other === name).length;
  const more = (name: string): number => times(name, now) - times(name, earlier);
  const gone: string[] = [...new Set(earlier)].filter((name: string) => more(name) < 0);
  const come: string[] = [...new Set(now)].filter((name: string) => more(name) > 0);

  return [
    ...gone.map((name: string) => fill(after.isPlaying ? TEXTS.table.goes : TEXTS.table.goesAfterwards, { name })),
    ...come.map((name: string) => fill(TEXTS.table.comes, { name })),
  ];
}

/** Somebody else has switched the counting aid between two views, in words: it counts for everybody. The pace one notices by itself. */
export function aidOf(before: RoomScreen, { pace, countAlongBy }: RoomScreen): string[] {
  return countAlongBy === null || pace.countAlong === before.pace.countAlong
    ? []
    : [fill(pace.countAlong ? TEXTS.table.startsCounting : TEXTS.table.stopsCounting, { name: countAlongBy })];
}

function othersAt({ seats }: RoomScreen): string[] {
  return seats.filter(({ isFree, isMe }: SeatScreen) => !isFree && !isMe).map(({ name }: SeatScreen) => name);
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
    [earlier.result === null && now.result !== null && now.contract !== null, soundOf(now.result)],
  ];

  return happened.filter(([hasHappened]: [boolean, Sound]) => hasHappened).map(([, sound]: [boolean, Sound]) => sound);
}

function soundOf(result: ResultScreen | null): Sound {
  return result?.hasWon === true
    ? 'gameWon'
    : result?.hasWon === false
      ? 'gameLost'
      : result?.isRoundWon === true
        ? 'roundWon'
        : 'roundLost';
}

/**
 * The same in words, for somebody who does not see the table: what the others say and play, who takes the trick, and what that means for
 * the bid. Suits and cards have the given names.
 */
export function sentencesOf(before: RoomScreen, after: RoomScreen, names: CardNames): string[] {
  const earlier: TableScreen | null = before.table;
  const now: TableScreen | null = after.table;

  if (earlier === null || now === null) {
    return [];
  }

  const said: number = numberOfCalls(before);
  const calls: string[] = after.seats
    .filter(({ isMe, lastCall }: SeatScreen) => !isMe && lastCall !== null && lastCall.number > said)
    .flatMap((seat: SeatScreen) => callInWords(seat, names));
  const announced: string[] = announcementInWords(after, announcementOf(earlier, now), now.contract?.bid, names);
  const played: TrickCard | undefined = now.trick.at(-1);
  const cards: string[] =
    played === undefined || played.place === 'Me' || played.card === earlier.trick.at(-1)?.card
      ? []
      : [fill(TEXTS.spoken.plays, { name: nameAt(after, played.place), card: cardName(played.card, names) })];
  const winner: Place | undefined = now.trick.find((card: TrickCard) => card.isWinning)?.place;
  const isTaken: boolean = now.isTrickFull && !earlier.isTrickFull && winner !== undefined;
  const taken: string = winner === 'Me' ? TEXTS.spoken.takeYours : fill(TEXTS.spoken.takes, { name: nameAt(after, winner) });

  return [...calls, ...announced, ...cards, ...(isTaken ? [taken] : []), ...markInWords(earlier, now, names)];
}

/** A Sidi or Barrani is not among them: it may end the bidding, and then no seat shows a call any more. */
function callInWords({ name, lastCall, lastBid }: SeatScreen, names: CardNames): string[] {
  return lastCall?.kind === 'Pass'
    ? [fill(TEXTS.spoken.passes, { name })]
    : lastCall?.kind === 'Bid' && lastBid !== null
      ? [fill(TEXTS.spoken.bids, { name, bid: bidLabel(lastBid, names) })]
      : [];
}

function announcementInWords(room: RoomScreen, news: Announcement | null, bid: Bid | undefined, names: CardNames): string[] {
  if (news === null || bid === undefined) {
    return [];
  }

  const { by, call }: Announcement = news;

  return call === null
    ? [fill(by === 'Me' ? TEXTS.spoken.youPlay : TEXTS.spoken.isPlayed, { name: nameAt(room, by), bid: bidLabel(bid, names) })]
    : by === 'Me'
      ? []
      : [fill(TEXTS.spoken.doubles, { name: nameAt(room, by), call: call === 'Sidi' ? TEXTS.calls.Sidi : TEXTS.calls.Barrani })];
}

/** Whether the bid is made or no longer can be: said once, when its mark appears. */
function markInWords(before: TableScreen, { count, contract }: TableScreen, names: CardNames): string[] {
  const isMade: boolean | null = count?.isMade ?? null;

  return isMade === null || contract === null || isMade === before.count?.isMade
    ? []
    : [fill(isMade ? TEXTS.spoken.made : TEXTS.spoken.failed, { bid: bidLabel(contract.bid, names) })];
}

function nameAt(room: RoomScreen, place: Place | undefined): string {
  return room.seats.find((seat: SeatScreen) => seat.place === place)?.name ?? '';
}

function isBidding(table: TableScreen): boolean {
  return table.question !== 'PlayCard' && table.question !== 'None';
}

function numberOfCalls(room: RoomScreen): number {
  return Math.max(...room.seats.map((seat: SeatScreen) => seat.lastCall?.number ?? 0));
}
