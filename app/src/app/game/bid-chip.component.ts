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
  templateUrl: './bid-chip.component.html',
  styleUrl: './bid-chip.component.scss',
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
