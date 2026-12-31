import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { TEXTS } from '../texts/texts';
import { cardName } from './card-names';
import { Decks } from './decks';

/** One card in the chosen deck; without a code it shows its back. */
@Component({
  selector: 'app-playing-card',
  template: `
    @if (source(); as address) {
      <img [src]="address" [alt]="name()" draggable="false" />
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

  public readonly code: InputSignal<string | null> = input<string | null>(null);

  protected readonly name: Signal<string> = computed(() => {
    const code: string | null = this.code();

    return code === null ? TEXTS.cards.back : cardName(code);
  });
  protected readonly source: Signal<string | null> = computed(() => {
    const deck: string | null = this.decks.current();

    return deck === null ? null : `/decks/${deck}/${this.code() ?? 'back'}.webp`;
  });
}
