import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { Deck } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { cardName, Corner, cornerOf } from './card-names';
import { Decks, pictureOf } from './decks';
import { Suits, SuitStyle } from './suits';
import { Shape } from './symbols';
import { TypeIconComponent } from './type-icon.component';

/** One card in the chosen deck; without a code it shows its back. */
@Component({
  selector: 'app-playing-card',
  imports: [TypeIconComponent],
  template: `
    @if (source(); as address) {
      <img [src]="address" [alt]="name()" draggable="false" />
    }
    @if (corner(); as drawn) {
      <span class="corner" [class.corner--red]="isRed()" aria-hidden="true">
        {{ drawn.rank }}
        <app-type-icon [type]="drawn.suit" [deck]="deck()" />
      </span>
    }
  `,
  styles: `
    :host {
      position: relative;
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

    .corner {
      position: absolute;
      inset: 0 auto auto 0;
      display: grid;
      gap: 1px;
      justify-items: center;
      // Wide enough for the symbol that is printed below: no crumb of it stays beside the number.
      min-width: calc(var(--card-width) * 0.39);
      padding: 2px 2px 3px;
      border-radius: 0 0 6px;
      background: #fff;
      color: var(--ink);
      font-size: max(18px, calc(var(--card-width) * 0.24));
      font-weight: 700;
      line-height: 1;
      letter-spacing: -0.06em;
      user-select: none;

      app-type-icon {
        font-size: 0.72em;
      }

      &--red {
        color: var(--red);
      }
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

  private readonly style: Signal<SuitStyle> = computed(() => this.suits.of(this.deck()));
  protected readonly name: Signal<string> = computed(() => {
    const code: string | null = this.code();
    const by: string | null = this.by();
    const name: string = code === null ? TEXTS.cards.back : cardName(code, this.style().names);

    return by === null ? name : fill(TEXTS.cards.of, { card: name, name: by });
  });
  protected readonly source: Signal<string | null> = computed(() => {
    const deck: Deck | null = this.deck() ?? this.decks.current();

    return deck === null ? null : pictureOf(deck, this.code() ?? 'back');
  });
  /** Written by the app on every deck: what stands on the pictures themselves is too small for a phone. */
  protected readonly corner: Signal<Corner | null> = computed(() => {
    const code: string | null = this.code();

    return code === null ? null : cornerOf(code, this.style().names);
  });
  /** A rank is written in the colour of its suit, if that has only one. */
  protected readonly isRed: Signal<boolean> = computed(() => {
    const corner: Corner | null = this.corner();

    return corner !== null && this.style().symbols[corner.suit].every(({ colour }: Shape) => colour === 'red');
  });
}
