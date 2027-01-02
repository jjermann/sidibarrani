import { DestroyRef, inject, Signal, signal, WritableSignal } from '@angular/core';
import { whenBack } from '../shared/when-back';
import { TEXTS } from '../texts/texts';

/** What keeps somebody from the other half of the app. */
export type Obstacle = keyof typeof TEXTS.start.obstacles;

/** What somebody wants there: it happens at once. It ends the address, and the start page there takes it out again. */
export type Wish = 'play' | 'code';

/** The app has two halves, each with an address of its own, and the other one may be out of reach. */
export interface OtherHalf {
  /** Empty if nothing is in the way, as far as one knows. */
  readonly obstacle: Signal<Obstacle | ''>;
  /** Goes there. It only ends if one is still here after all: where nobody answers one stays, and the obstacle says why. */
  go(wish: Wish): Promise<void>;
}

/** Longer than any answer takes: then the line is dead. */
const PATIENCE_MS: number = 8000;
const NOT_FOUND: number = 404;

/**
 * The way to the other half, for as long as whoever asks for it lives. Nobody leaves before somebody has answered there: the browser would show
 * a page of its own, and from the home screen there is no way back from that.
 *
 * @param start its start page
 * @param sign what only answers where that half is; if it is stored on this device, that is an answer too
 * @param obstacle what one knows before the first answer
 */
export function wayTo(start: string, sign: string, obstacle: WritableSignal<Obstacle | ''> = signal<Obstacle | ''>('')): OtherHalf {
  const destroyRef: DestroyRef = inject(DestroyRef);
  let newest: Promise<Response | null> | undefined;

  const look: () => Promise<Obstacle | ''> = async () => {
    const asked: Promise<Response | null> = answerOf(sign).catch(() => null);
    newest = asked;
    const answer: Response | null = await asked;
    const found: Obstacle | '' = answer?.ok === true ? '' : answer?.status === NOT_FOUND ? 'NotHere' : 'NoConnection';

    // A line that was dead may give up only after the next one has answered.
    if (asked === newest) {
      obstacle.set(found);
    }

    return found;
  };

  void look();
  whenBack(() => void look());

  return {
    obstacle: obstacle.asReadonly(),
    go: async (wish: Wish): Promise<void> => {
      // Whoever has gone elsewhere meanwhile is not called back.
      if ((await look()) === '' && !destroyRef.destroyed) {
        location.assign(`${start}?${wish}`);
        // By then this page is gone. Otherwise somebody has stopped that, or the browser has brought the page back.
        await new Promise((resolve) => setTimeout(resolve, PATIENCE_MS));
      }
    },
  };
}

// Browsers only store files with HTTPS, and on the computer itself; and some refuse it in a private window.
async function answerOf(address: string): Promise<Response> {
  const kept: Response | undefined = 'caches' in globalThis ? await caches.match(address).catch(() => undefined) : undefined;

  return kept ?? fetch(address, { signal: AbortSignal.timeout(PATIENCE_MS) });
}
