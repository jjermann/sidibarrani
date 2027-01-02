import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { Deck } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { cardName, CardNames } from './card-names';
import { BACK, Decks, pictureOf } from './decks';
import { Suits } from './suits';

/** One card in the chosen deck, as it is printed and with nothing on it; without a code it shows its back. */
@Component({
  selector: 'app-playing-card',
  template: `
    @if (source(); as address) {
      <!-- sync: a browser with much to do would otherwise paint the card first, white, and its picture a moment later. -->
      <img [src]="address" [alt]="name()" decoding="sync" draggable="false" />
    }
  `,
  styles: `
    :host {
      display: block;
      width: var(--card-width);
      aspect-ratio: 400 / 625;
      border-radius: calc(var(--card-width) * 0.07);
      background: #fff;
      box-shadow: 0 1px 3px rgb(0 0 0 / 45%);
      overflow: hidden;
    }

    img {
      display: block;
      width: 100%;
      height: 100%;
      object-fit: fill;
      user-select: none;
    }
  `,
})
export class PlayingCardComponent {
  private readonly decks: Decks = inject(Decks);
  private readonly suits: Suits = inject(Suits);

  public readonly code: InputSignal<string | null> = input<string | null>(null);
  /** Who has played it, for somebody who does not see where it lies. */
  public readonly by: InputSignal<string | null> = input<string | null>(null);
  /** Another deck than the chosen one. */
  public readonly deck: InputSignal<Deck | null> = input<Deck | null>(null);

  private readonly names: Signal<CardNames> = computed(() => this.suits.of(this.deck()).names);
  protected readonly name: Signal<string> = computed(() => {
    const code: string | null = this.code();
    const by: string | null = this.by();
    const name: string = code === null ? TEXTS.cards.back : cardName(code, this.names());

    return by === null ? name : fill(TEXTS.cards.of, { card: name, name: by });
  });
  protected readonly source: Signal<string | null> = computed(() => {
    const deck: Deck | null = this.deck() ?? this.decks.current();

    return deck === null ? null : pictureOf(deck, this.code() ?? BACK);
  });
}
