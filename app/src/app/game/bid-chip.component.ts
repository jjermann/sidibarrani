import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { Bid } from '../api/types';
import { Suits } from '../cards/suits';
import { TypeIconComponent } from '../cards/type-icon.component';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { bidLabel, pointsLabel } from './labels';

/** A bid as it is shown everywhere: points and the drawn symbol on paper. */
@Component({
  selector: 'app-bid-chip',
  imports: [TypeIconComponent],
  template: `
    <span class="chip" role="img" [attr.aria-label]="name()">
      <span class="chip__points" [class.chip__points--missed]="isMade() === false">{{ points() }} </span>
      <app-type-icon [type]="bid().type" />
      @if (isMade()) {
        <svg class="chip__check" viewBox="0 0 20 20" aria-hidden="true"><path d="M5 10.4 8.7 14 15 6.6" /></svg>
      }
    </span>
  `,
  styles: `
    :host {
      display: inline-flex;
    }

    .chip {
      display: inline-flex;
      align-items: center;
      gap: 0.35em;
      padding: 0.1em 0.6em;
      border-radius: 0.7em;
      background: var(--paper);
      color: var(--ink);
      font-weight: 700;
      font-variant-numeric: tabular-nums;
      white-space: nowrap;

      // Crossed out, but not the suit beside it: that is still trump.
      &__points--missed {
        position: relative;

        &::after {
          content: '';
          position: absolute;
          inset: 12% -4px;
          background: linear-gradient(
            to bottom right,
            transparent calc(50% - 1.5px),
            var(--red) calc(50% - 1.5px) calc(50% + 1.5px),
            transparent calc(50% + 1.5px)
          );
        }
      }

      &__check {
        width: 0.95em;
        height: 0.95em;
        margin-left: -0.1em;
        fill: none;
        stroke: currentcolor;
        stroke-linecap: round;
        stroke-linejoin: round;
        stroke-width: 3.6;
      }
    }
  `,
})
export class BidChipComponent {
  private readonly suits: Suits = inject(Suits);

  public readonly bid: InputSignal<Bid> = input.required<Bid>();
  /** Whether it is made, or false once it no longer can be: then it has a mark. Null while both can happen, and where nobody counts. */
  public readonly isMade: InputSignal<boolean | null> = input<boolean | null>(null);

  protected readonly name: Signal<string> = computed(() => {
    const bid: string = bidLabel(this.bid(), this.suits.names());
    const isMade: boolean | null = this.isMade();

    return isMade === null ? bid : fill(isMade ? TEXTS.spoken.bidMade : TEXTS.spoken.bidFailed, { bid });
  });
  protected readonly points: Signal<string> = computed(() => pointsLabel(this.bid().points));
}
