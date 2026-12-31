import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { Bid } from '../api/types';
import { BidChipComponent } from './bid-chip.component';

/** Filled in for a `{bid}`, it leaves the place open where `app-bid-text` draws the bid. */
export const BID_PLACE: string = '{bid}';

interface Parts {
  readonly before: string;
  readonly bid: Bid | null;
  readonly after: string;
}

/** A sentence that may have a bid in it, drawn like every bid. */
@Component({
  selector: 'app-bid-text',
  imports: [BidChipComponent],
  template: `
    {{ parts().before }}
    @if (parts().bid; as drawn) {
      <app-bid-chip [bid]="drawn" />
    }
    {{ parts().after }}
  `,
  styles: `
    :host {
      display: inline-flex;
      flex-wrap: wrap;
      gap: 0 0.35em;
      align-items: center;
      justify-content: center;
    }
  `,
})
export class BidTextComponent {
  public readonly text: InputSignal<string> = input.required<string>();
  public readonly bid: InputSignal<Bid | null> = input.required<Bid | null>();

  protected readonly parts: Signal<Parts> = computed(() => {
    const [before = '', after]: string[] = this.text().split(BID_PLACE);

    return { before, bid: after === undefined ? null : this.bid(), after: after ?? '' };
  });
}
