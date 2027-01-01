import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { Bid } from '../api/types';
import { Suits } from '../cards/suits';
import { TypeIconComponent } from '../cards/type-icon.component';
import { bidLabel, pointsLabel } from './labels';

/** A bid as it is shown everywhere: points and the drawn symbol on paper. */
@Component({
  selector: 'app-bid-chip',
  imports: [TypeIconComponent],
  template: `<span class="chip" role="img" [attr.aria-label]="name()">{{ points() }} <app-type-icon [type]="bid().type" /></span>`,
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
    }
  `,
})
export class BidChipComponent {
  private readonly suits: Suits = inject(Suits);

  public readonly bid: InputSignal<Bid> = input.required<Bid>();

  protected readonly name: Signal<string> = computed(() => bidLabel(this.bid(), this.suits.names()));
  protected readonly points: Signal<string> = computed(() => pointsLabel(this.bid().points));
}
