import { computed, inject, Injectable, Signal } from '@angular/core';
import { Deck, DeckSuits, GameType } from '../api/types';
import { CARD_NAMES } from '../texts/texts';
import { CardNames } from './card-names';
import { Decks } from './decks';
import { CardSymbol, SYMBOLS } from './symbols';

/** What a kind of suits is called, and how it is drawn. */
export interface SuitStyle {
  readonly names: CardNames;
  readonly symbols: Record<GameType, CardSymbol>;
}

/**
 * The names and symbols that go with the deck this person has chosen. Whatever shows or says a suit or a card asks here, so another deck
 * changes all of it at once, also in the middle of a game.
 */
@Injectable({ providedIn: 'root' })
export class Suits {
  private readonly decks: Decks = inject(Decks);

  public readonly names: Signal<CardNames> = computed(() => this.of(null).names);

  /** Those of another deck, for somebody who looks at it before choosing; for null those of the chosen one. */
  public of(deck: Deck | null): SuitStyle {
    const suits: DeckSuits = (deck ?? this.decks.current())?.suits ?? 'French';

    return { names: CARD_NAMES[suits], symbols: SYMBOLS[suits] };
  }
}
