import { computed, inject, Injectable, Signal, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Deck } from '../api/types';
import { stored } from '../shared/stored';

/** The decks of the server and the one this person chose. The server names the default first. */
@Injectable({ providedIn: 'root' })
export class Decks {
  private readonly all: WritableSignal<Deck[]> = signal<Deck[]>([]);

  public readonly available: Signal<Deck[]> = this.all.asReadonly();
  public readonly chosen: WritableSignal<string> = stored('sidibarrani.deck', '');
  public readonly current: Signal<string | null> = computed(() => {
    const decks: Deck[] = this.all();

    return (decks.find((deck: Deck) => deck.key === this.chosen()) ?? decks[0])?.key ?? null;
  });

  public constructor() {
    void inject(RoomApi)
      .decks()
      .then((decks: Deck[]) => {
        this.all.set(decks);
      });
  }
}
