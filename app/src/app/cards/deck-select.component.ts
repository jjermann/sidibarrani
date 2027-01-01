import { Component, inject, Signal } from '@angular/core';
import { Deck } from '../api/types';
import { TEXTS } from '../texts/texts';
import { Decks } from './decks';

/** The pictures on the cards, for this browser alone. */
@Component({
  selector: 'app-deck-select',
  template: `
    <label class="option">
      <span>{{ texts.table.deck }}</span>
      <select (change)="choose($event)">
        @for (deck of available(); track deck.key) {
          <option [value]="deck.key" [selected]="deck.key === current()?.key">{{ deck.name }}</option>
        }
      </select>
    </label>
  `,
})
export class DeckSelectComponent {
  private readonly decks: Decks = inject(Decks);

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly available: Signal<Deck[]> = this.decks.available;
  protected readonly current: Signal<Deck | null> = this.decks.current;

  protected choose(event: Event): void {
    this.decks.chosen.set((event.target as HTMLSelectElement).value);
  }
}
