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
  template: `
    <span class="who">{{ text().who }}</span>
    @if (text().call; as call) {
      <span class="stamp">{{ call }}</span>
    }
    @if (text().bid; as bid) {
      <app-bid-chip [bid]="bid" />
    }
  `,
  styles: `
    :host {
      display: grid;
      gap: 6px;
      place-content: center;
      justify-items: center;
      pointer-events: none;
      animation: strike 0.35s cubic-bezier(0.3, 1.5, 0.6, 1);
    }

    // So narrow that it leaves the names at both sides free.
    .who {
      max-width: 190px;
      padding: 6px 16px;
      border-radius: 1.2em;
      background: rgb(0 0 0 / 75%);
      font-weight: 600;
      text-align: center;
      text-wrap: balance;
      white-space: pre-line;
    }

    .stamp {
      font-size: 2.8rem;
      box-shadow: 0 10px 40px rgb(0 0 0 / 55%);
    }

    app-bid-chip {
      font-size: 2.2rem;
      filter: drop-shadow(0 10px 20px rgb(0 0 0 / 50%));
    }

    @keyframes strike {
      from {
        opacity: 0;
        transform: scale(2.2);
      }
    }
  `,
})
export class AnnouncementComponent {
  public readonly text: InputSignal<AnnouncementText> = input.required<AnnouncementText>();
}
