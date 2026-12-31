import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { ContractScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** What counts at the moment, always in the same place: the highest bid, later what is played, by whom, and whether it is doubled. */
@Component({
  selector: 'app-contract',
  imports: [BidChipComponent],
  template: `
    <div class="contract">
      <app-bid-chip [bid]="contract().bid" />
      @if (doubled(); as text) {
        <span class="stamp">{{ text }}</span>
      }
    </div>
    <span class="by">{{ by() }}</span>
  `,
  styles: `
    :host {
      display: grid;
      justify-items: center;
      min-width: 0;
    }

    .contract {
      display: flex;
      gap: 8px;
      align-items: center;
      font-size: 1.1rem;
    }

    .stamp {
      font-size: 0.85rem;
    }

    .by {
      max-width: 100%;
      overflow: hidden;
      color: var(--on-felt-soft);
      font-size: 0.8rem;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
  `,
})
export class ContractComponent {
  public readonly contract: InputSignal<ContractScreen> = input.required<ContractScreen>();
  /** Whose bid it is. */
  public readonly by: InputSignal<string> = input.required<string>();

  protected readonly doubled: Signal<string> = computed(() => TEXTS.calls.doubled[this.contract().doubled]);
}
