import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { ContractScreen, CountScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** What counts at the moment: who bids or plays, what, and whether it is doubled. */
@Component({
  selector: 'app-contract',
  imports: [BidChipComponent],
  template: `
    <span class="by">{{ by() }}</span>
    <div class="contract">
      <app-bid-chip [bid]="contract().bid" [isMade]="count()?.isMade ?? null" />
      @if (doubled(); as text) {
        <span class="stamp">{{ text }}</span>
      }
    </div>
  `,
  styles: `
    :host {
      display: grid;
      gap: 1px;
      justify-items: start;
      min-width: 0;
    }

    .contract {
      display: flex;
      gap: 8px;
      align-items: center;
      font-size: 1.05rem;
    }

    .stamp {
      font-size: 0.875rem;
    }

    // With a mark, or with wide letters, a narrow phone has no room for the whole stamp. It may go almost up to the menu, and if that is
    // not enough, only its last word is seen: how many times the round counts.
    :host(.isCounted) {
      margin-right: -6px;

      .contract {
        min-width: 0;
        max-width: 100%;
      }

      .stamp {
        display: flex;
        flex-direction: column;
        justify-content: flex-end;
        box-sizing: content-box;
        height: 1lh;
        overflow: hidden;
        text-align: center;
        white-space: normal;
      }
    }

    .by {
      max-width: 100%;
      overflow: hidden;
      color: var(--on-felt-soft);
      font-size: 0.875rem;
      line-height: 1.2;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
  host: { '[class.isCounted]': 'count() !== null' },
})
export class ContractComponent {
  public readonly contract: InputSignal<ContractScreen> = input.required<ContractScreen>();
  /** Whose bid it is, as the beginning of a sentence. */
  public readonly by: InputSignal<string> = input.required<string>();
  /** What the table counts along, or null if it does not. */
  public readonly count: InputSignal<CountScreen | null> = input.required<CountScreen | null>();

  protected readonly doubled: Signal<string> = computed(() => TEXTS.calls.doubled[this.contract().doubled]);
}
