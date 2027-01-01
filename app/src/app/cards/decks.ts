import { computed, inject, Injectable, Signal, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Deck } from '../api/types';
import { stored } from '../shared/stored';
import { CARD_CODES } from './card-names';

/** The decks of the server and the one this person chose. The server names the default first. */
@Injectable({ providedIn: 'root' })
export class Decks {
  private readonly all: WritableSignal<Deck[]> = signal<Deck[]>([]);

  public readonly available: Signal<Deck[]> = this.all.asReadonly();
  public readonly chosen: WritableSignal<string> = stored('sidibarrani.deck', '');
  public readonly current: Signal<Deck | null> = computed(() => {
    const decks: Deck[] = this.all();

    return decks.find((deck: Deck) => deck.key === this.chosen()) ?? decks[0] ?? null;
  });
  /** Where every picture of the current deck lies. A table fetches them all at once, so that no card is white when it falls. */
  public readonly pictures: Signal<string[]> = computed(() => {
    const deck: Deck | null = this.current();

    return deck === null ? [] : CARD_CODES.map((code: string) => pictureOf(deck, code));
  });

  public constructor() {
    void inject(RoomApi)
      .decks()
      .then((decks: Deck[]) => {
        this.all.set(decks);
      });
  }
}

export function pictureOf(deck: Deck, code: string): string {
  return `/decks/${deck.key}/${code}.webp`;
}
