import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { CountScreen } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

/** What the table counts along, in one line below the score: the card points of this round, ours first, and the trumps still to come. */
@Component({
  selector: 'app-count',
  template: `
    <span class="part" role="img" [attr.aria-label]="inWords()">
      <span class="name">{{ texts.result.lines.CardPoints }} </span><strong>{{ points() }}</strong>
    </span>
    @if (count().trumpsLeft !== null) {
      <span class="part">
        <span class="name">{{ texts.table.trumpsLeft }} </span><strong>{{ count().trumpsLeft }}</strong>
      </span>
    }
  `,
  styles: `
    // The first column is as wide as the longest points: nothing moves when they grow.
    :host {
      display: grid;
      grid-template-columns: minmax(max-content, 11.2em) max-content;
      column-gap: 12px;
      font-size: min(1rem, 4.45vw);
      font-variant-numeric: tabular-nums;
      line-height: 19px;
      white-space: nowrap;
    }

    .part {
      display: flex;
      align-items: baseline;
    }

    .name {
      margin-right: 0.4em;
      color: var(--on-felt-soft);
      font-size: min(0.875rem, 4.375vw);
      line-height: 1;
    }

    @media (height < 520px) and (orientation: landscape) {
      :host {
        grid-template-columns: max-content;
      }
    }
  `,
})
export class CountComponent {
  public readonly count: InputSignal<CountScreen> = input.required<CountScreen>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly points: Signal<string> = computed(() => fill(TEXTS.table.cardPoints, this.count().cardPoints));
  protected readonly inWords: Signal<string> = computed(() => fill(TEXTS.spoken.cardPoints, this.count().cardPoints));
}
