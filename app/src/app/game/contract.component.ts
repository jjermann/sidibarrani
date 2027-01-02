import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { ContractScreen, CountScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** What counts at the moment: who bids or plays, what, and whether it is doubled. */
@Component({
  selector: 'app-contract',
  imports: [BidChipComponent],
  template: `
    <div class="contract">
      <span class="by">{{ by() }}</span>
      <app-bid-chip class="bid" [bid]="contract().bid" [isMade]="count()?.isMade ?? null" />
      @if (doubled(); as text) {
        <span class="stamp">{{ text }}</span>
      }
    </div>
  `,
  styles: `
    // It may go almost up to the menu.
    :host {
      min-width: 0;
      margin-right: -6px;
      container-type: inline-size;
    }

    .contract {
      display: grid;
      grid-template: 'by by' 'bid stamp' / max-content minmax(0, 1fr);
      gap: 5px 8px;
      align-items: center;
    }

    .by {
      grid-area: by;
      overflow: hidden;
      color: var(--on-felt-soft);
      font-size: 0.875rem;
      line-height: 1.2;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .bid {
      grid-area: bid;
      font-size: min(1.05rem, 4.8vw);
      // Flatter than elsewhere: so it is clear of the name, and the head no higher.
      line-height: 1.2;
    }

    // A narrow phone has no room for the whole of it. Then only its last word is seen: how many times the round counts.
    .stamp {
      display: flex;
      flex-direction: column;
      grid-area: stamp;
      justify-content: flex-end;
      justify-self: start;
      box-sizing: content-box;
      max-width: calc(100% - 1.1em);
      height: 1lh;
      overflow: hidden;
      font-size: 0.875rem;
      text-align: center;
      white-space: normal;
    }

    // Where not even that has room beside the longest bid, it stands beside the name.
    @container (width < 19ch) {
      .contract:has(.stamp) {
        grid-template: 'by stamp' 'bid bid' / minmax(0, max-content) 38px;
      }

      .stamp {
        margin-block: -3px -1px;
        line-height: 1;
      }
    }
  `,
})
export class ContractComponent {
  public readonly contract: InputSignal<ContractScreen> = input.required<ContractScreen>();
  /** Whose bid it is, as the beginning of a sentence. */
  public readonly by: InputSignal<string> = input.required<string>();
  /** What the table counts along, or null if it does not. */
  public readonly count: InputSignal<CountScreen | null> = input.required<CountScreen | null>();

  protected readonly doubled: Signal<string> = computed(() => TEXTS.calls.doubled[this.contract().doubled]);
}
