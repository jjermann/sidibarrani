import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { ContractScreen, CountScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** What counts at the moment: who bids or plays, what, and whether it is doubled. */
@Component({
  selector: 'app-contract',
  imports: [BidChipComponent],
  templateUrl: './contract.component.html',
  styleUrl: './contract.component.scss',
})
export class ContractComponent {
  public readonly contract: InputSignal<ContractScreen> = input.required<ContractScreen>();
  /** Whose bid it is, as the beginning of a sentence. */
  public readonly by: InputSignal<string> = input.required<string>();
  /** What the table counts along, or null if it does not. */
  public readonly count: InputSignal<CountScreen | null> = input.required<CountScreen | null>();

  protected readonly doubled: Signal<string> = computed(() => TEXTS.calls.doubled[this.contract().doubled]);
}
