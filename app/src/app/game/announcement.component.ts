import { Component, input, InputSignal } from '@angular/core';
import { Bid } from '../api/types';
import { BidChipComponent } from './bid-chip.component';

export interface AnnouncementText {
  /** Whom it is about, or a whole sentence. */
  readonly who: string;
  /** What was called, large as a stamp. */
  readonly call?: string;
  /** What is played. */
  readonly bid?: Bid;
}

/** For a moment large in the middle of the table, so that nobody misses it. What it says stays visible above, small. */
@Component({
  selector: 'app-announcement',
  imports: [BidChipComponent],
  templateUrl: './announcement.component.html',
  styleUrl: './announcement.component.scss',
})
export class AnnouncementComponent {
  public readonly text: InputSignal<AnnouncementText> = input.required<AnnouncementText>();
}
