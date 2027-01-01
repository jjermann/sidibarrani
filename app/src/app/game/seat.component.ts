import { Component, computed, input, InputSignal, linkedSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { CallScreen, SeatScreen } from '../api/types';
import { TEXTS } from '../texts/texts';
import { BidChipComponent } from './bid-chip.component';

/** One of the four seats: who sits there, whether they are asked, and what they said last, which pops up below the name. */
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
  /** The number of the highest bid among everything said. */
  public readonly highestCall: InputSignal<number> = input.required<number>();
  /** While one bids, every line has its place, so that nothing moves when it is filled. */
  public readonly isBidding: InputSignal<boolean> = input.required<boolean>();
  public readonly standIn: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly name: Signal<string> = computed(() => (this.seat().isMe ? TEXTS.table.you : this.seat().name));
  // For somebody new an AI only plays this one round to its end, and that is what stands there.
  protected readonly isAi: Signal<boolean> = computed(() => this.seat().isFree || (this.seat().hasStandIn && !this.seat().isNew));
  // On the own screen a button says it: whoever reads this is there.
  protected readonly isAway: Signal<boolean> = computed(() => !this.seat().isPresent && !this.seat().isMe);
  // A list of one: a new call is a new element, and that is what makes it pop up, also when the same is said again.
  protected readonly calls: Signal<CallScreen[]> = computed(() =>
    [this.seat().lastCall].filter((call: CallScreen | null) => call !== null),
  );
  protected readonly first: Signal<string> = computed(() => {
    const { playsFirst, isMe }: SeatScreen = this.seat();

    return !playsFirst ? '' : isMe ? TEXTS.table.youPlayFirst : TEXTS.table.playsFirst;
  });
  /** By some rules whoever bids highest also leads. Its line stays for the rest of the bidding, or the bid below it would jump. */
  protected readonly hasFirst: Signal<boolean> = linkedSignal<string, boolean>({
    source: this.first,
    computation: (first: string, before?: { value: boolean }) => this.isBidding() && (first !== '' || before?.value === true),
  });
}
