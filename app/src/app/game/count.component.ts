import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { CountScreen } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

/** What the table counts along, in one line below the score: the card points of this round, ours first, and the trumps still to come. */
@Component({
  selector: 'app-count',
  templateUrl: './count.component.html',
  styleUrl: './count.component.scss',
})
export class CountComponent {
  public readonly count: InputSignal<CountScreen> = input.required<CountScreen>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly points: Signal<string> = computed(() => fill(TEXTS.table.cardPoints, this.count().cardPoints));
  protected readonly inWords: Signal<string> = computed(() => fill(TEXTS.spoken.cardPoints, this.count().cardPoints));
}
