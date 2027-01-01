import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { Deck, GameType } from '../api/types';
import { Suits } from './suits';
import { CardSymbol } from './symbols';

/** A game type as it is shown everywhere: one drawing in its own colours, on paper. */
@Component({
  selector: 'app-type-icon',
  template: `
    <svg viewBox="0 0 32 32" aria-hidden="true">
      @for (shape of symbol(); track $index) {
        <path [attr.class]="shape.colour" [attr.d]="shape.path" />
      }
    </svg>
  `,
  styles: `
    :host {
      display: inline-flex;
    }

    svg {
      width: 1.15em;
      height: 1.15em;
      overflow: visible;
    }

    .ink {
      fill: var(--ink);
    }

    .red {
      fill: var(--red);
    }

    // What is bright would be lost on paper without an edge.
    .yellow,
    .green,
    .white {
      stroke: var(--ink);
      stroke-width: 2.2;
      stroke-linejoin: round;
    }

    .yellow {
      fill: #fbd72b;
    }

    .green {
      fill: #1a7036;
    }

    .white {
      fill: #fff;
    }
  `,
})
export class TypeIconComponent {
  private readonly suits: Suits = inject(Suits);

  public readonly type: InputSignal<GameType> = input.required<GameType>();
  /** Another deck than the chosen one. */
  public readonly deck: InputSignal<Deck | null> = input<Deck | null>(null);

  protected readonly symbol: Signal<CardSymbol> = computed(() => this.suits.of(this.deck()).symbols[this.type()]);
}
