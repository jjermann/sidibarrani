import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { ContractScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** What counts at the moment, always in the same place: who bids or plays, what, and whether it is doubled. */
@Component({
  selector: 'app-contract',
  imports: [BidChipComponent],
  template: `
    <span class="by">{{ by() }}</span>
    <div class="contract">
      <app-bid-chip [bid]="contract().bid" />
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
      font-size: 0.85rem;
    }

    .by {
      max-width: 100%;
      overflow: hidden;
      color: var(--on-felt-soft);
      font-size: 0.8rem;
      line-height: 1.2;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class ContractComponent {
  public readonly contract: InputSignal<ContractScreen> = input.required<ContractScreen>();
  /** Whose bid it is, as the beginning of a sentence. */
  public readonly by: InputSignal<string> = input.required<string>();

  protected readonly doubled: Signal<string> = computed(() => TEXTS.calls.doubled[this.contract().doubled]);
}
