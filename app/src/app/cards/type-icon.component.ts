import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { GameType } from '../api/types';

// Drawn instead of written: at a small size the characters of a font for Kreuz and Schaufel look alike.
const SHAPES: Record<GameType, string> = {
  Hearts: 'M16 28C6 20 3 15 3 10.500A6.500 6.500 0 0 1 16 8a6.500 6.500 0 0 1 13 2.500C29 15 26 20 16 28Z',
  Spades: 'M16 2C10 9 3 13 3 19a6 6 0 0 0 11 3.300L12 30h8l-2-7.700A6 6 0 0 0 29 19C29 13 22 9 16 2Z',
  Diamonds: 'M16 2 26 16 16 30 6 16Z',
  Clubs:
    'M16 2.500a5.800 5.800 0 0 1 4.600 9.300 6.100 6.100 0 1 1-2.900 10.500L20 30h-8l2.300-7.700a6.100 6.100 0 1 1-2.900-10.500A5.800 5.800 0 0 1 16 2.500Z',
  Obenabe: 'M16 4 28 18H20V28H12V18H4Z',
  Undenufe: 'M16 28 4 14H12V4H20V14H28Z',
};

const RED: GameType[] = ['Hearts', 'Diamonds'];

/** A game type as it is shown everywhere: one drawing in its own colour, on paper. */
@Component({
  selector: 'app-type-icon',
  template: `<svg viewBox="0 0 32 32" aria-hidden="true" [class.red]="isRed()"><path [attr.d]="shape()" /></svg>`,
  styles: `
    :host {
      display: inline-flex;
    }

    svg {
      width: 1.15em;
      height: 1.15em;
      fill: var(--ink);
    }

    .red {
      fill: var(--red);
    }
  `,
})
export class TypeIconComponent {
  public readonly type: InputSignal<GameType> = input.required<GameType>();

  protected readonly shape: Signal<string> = computed(() => SHAPES[this.type()]);
  protected readonly isRed: Signal<boolean> = computed(() => RED.includes(this.type()));
}
