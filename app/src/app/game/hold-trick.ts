import { effect, signal, Signal, untracked, WritableSignal } from '@angular/core';
import { RoomScreen } from '../api/types';

const LONG_ENOUGH_MS: number = 1500;

export interface HeldRoom {
  readonly shown: Signal<RoomScreen | null>;
  /** This person has seen enough of the trick on the table. */
  release(): void;
}

/**
 * The views as they come, but a full trick stays for a moment, however fast somebody else leads the next one or puts it
 * away. Every view is a whole picture, so holding one back loses nothing.
 */
export function holdTrick(source: Signal<RoomScreen | null>): HeldRoom {
  const shown: WritableSignal<RoomScreen | null> = signal<RoomScreen | null>(null);
  let holdUntil: number = 0;

  effect((onCleanup) => {
    const next: RoomScreen | null = source();
    const before: RoomScreen | null = untracked(shown);
    const left: number = takesTrickAway(before, next) ? holdUntil - Date.now() : 0;

    if (left > 0) {
      const timer: ReturnType<typeof setTimeout> = setTimeout(() => {
        shown.set(next);
      }, left);
      onCleanup(() => {
        clearTimeout(timer);
      });
    } else {
      holdUntil = next?.table?.moment === before?.table?.moment ? holdUntil : Date.now() + LONG_ENOUGH_MS;
      shown.set(next);
    }
  });

  return {
    shown: shown.asReadonly(),
    release: (): void => {
      holdUntil = 0;
      shown.set(untracked(source));
    },
  };
}

// Whoever leads the next trick has seen enough of this one.
function takesTrickAway(before: RoomScreen | null, next: RoomScreen | null): boolean {
  return before?.table?.isTrickFull === true && next?.table?.isTrickFull === false && next.table.trick[0]?.place !== 'Me';
}
