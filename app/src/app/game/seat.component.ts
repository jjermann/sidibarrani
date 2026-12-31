import { Component, computed, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { CallScreen, SeatScreen } from '../api/types';
import { seatName } from '../seats';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** One of the four seats: who sits there, whether they are asked, and what they said last, which pops up beside the name. */
@Component({
  selector: 'app-seat',
  imports: [BidChipComponent],
  templateUrl: './seat.component.html',
  styleUrl: './seat.component.scss',
  host: { '[class.isMine]': 'seat().isMe' },
})
export class SeatComponent {
  public readonly seat: InputSignal<SeatScreen> = input.required<SeatScreen>();
  /** The highest bid so far is this seat's. */
  public readonly isHighest: InputSignal<boolean> = input.required<boolean>();
  public readonly standIn: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly name: Signal<string> = computed(() => (this.seat().isMe ? TEXTS.table.you : seatName(this.seat())));
  protected readonly isAi: Signal<boolean> = computed(() => this.seat().kind === 'Ai' || this.seat().hasStandIn);
  protected readonly isAway: Signal<boolean> = computed(() => this.seat().kind === 'Person' && !this.seat().isPresent);
  // A list of one: a new call is a new element, and that is what makes it pop up, also when the same is said again.
  protected readonly calls: Signal<CallScreen[]> = computed(() =>
    [this.seat().lastCall].filter((call: CallScreen | null) => call !== null),
  );
}
