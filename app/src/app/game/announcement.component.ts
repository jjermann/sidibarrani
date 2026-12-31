import { Component, input, InputSignal } from '@angular/core';
import { Bid } from '../api/types';
import { BidChipComponent } from './bid-chip.component';

export interface AnnouncementText {
  readonly who: string;
  /** What was called, large as a stamp; otherwise the bid that is played. */
  readonly call: string | null;
  readonly bid: Bid;
}

/** For a moment large in the middle of the table, so that nobody misses it. What it says stays visible above, small. */
@Component({
  selector: 'app-announcement',
  imports: [BidChipComponent],
  template: `
    <span class="who">{{ text().who }}</span>
    @if (text().call; as call) {
      <span class="stamp">{{ call }}</span>
    } @else {
      <app-bid-chip [bid]="text().bid" />
    }
  `,
  styles: `
    :host {
      position: absolute;
      z-index: 5;
      inset: 0;
      display: grid;
      gap: 6px;
      place-content: center;
      justify-items: center;
      pointer-events: none;
      animation: strike 0.35s cubic-bezier(0.3, 1.5, 0.6, 1);
    }

    .who {
      padding: 4px 14px;
      border-radius: 999px;
      background: rgb(0 0 0 / 60%);
      font-weight: 600;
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
