import { computed, inject, Injectable, Signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Deck } from '../api/types';
import { stored } from '../shared/stored';
import { CARD_NAMES } from '../texts/texts';
import { CARD_CODES } from './card-names';

/** The decks of the server and the one this person chose. The server names the default first. */
@Injectable({ providedIn: 'root' })
export class Decks {
  // As the server has described them last: so cards, names and symbols are right from the first moment, before it has answered.
  private readonly all: WritableSignal<Deck[]> = stored<Deck[]>('sidibarrani.decks', [], (decks: Deck[]) =>
    decks.every(({ suits }: Deck) => suits in CARD_NAMES),
  );

  public readonly available: Signal<Deck[]> = this.all.asReadonly();
  public readonly chosen: WritableSignal<string> = stored('sidibarrani.deck', '');
  public readonly current: Signal<Deck | null> = computed(() => {
    const decks: Deck[] = this.all();

    return decks.find((deck: Deck) => deck.key === this.chosen()) ?? decks[0] ?? null;
  });
  public constructor() {
    void inject(RoomApi)
      .decks()
      .then((decks: Deck[]) => {
        // If nobody could be asked, those of last time are still right.
        if (decks.length > 0) {
          this.all.set(decks);
        }
      });
  }

  /**
   * Fetches every picture of the current deck, so that no card is white when it falls. First those that one sees at once: on a slow line all
   * the others would hold them up.
   */
  public async fetchPictures(first: string[]): Promise<void> {
    const deck: Deck | null = this.current();

    if (deck !== null) {
      await Promise.all(first.map((code: string) => fetchPicture(deck, code)));
      await Promise.all(CARD_CODES.filter((code: string) => !first.includes(code)).map((code: string) => fetchPicture(deck, code)));
    }
  }
}

export function pictureOf(deck: Deck, code: string): string {
  return `decks/${deck.key}/${code}.webp`;
}

/** One that does not come must not keep the others waiting. */
async function fetchPicture(deck: Deck, code: string): Promise<void> {
  const picture: HTMLImageElement = new Image();
  picture.src = pictureOf(deck, code);
  await picture.decode().catch(() => undefined);
}
