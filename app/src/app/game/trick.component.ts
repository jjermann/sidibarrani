import { Component, computed, input, InputSignal, Signal } from '@angular/core';
import { Place, TrickCard } from '../api/types';
import { PlayingCardComponent } from '../cards/playing-card.component';
import { PLACE_CLASSES } from '../seats';

interface LyingCard extends TrickCard {
  readonly from: string;
  /** Where the card goes when the trick is taken in: to whoever won it. */
  readonly to: string;
  readonly by: string;
}

/** Up to four cards in the middle, each a little towards its player. They come from there and leave towards the winner. */
@Component({
  selector: 'app-trick',
  imports: [PlayingCardComponent],
  templateUrl: './trick.component.html',
  styleUrl: './trick.component.scss',
})
export class TrickComponent {
  public readonly cards: InputSignal<TrickCard[]> = input.required<TrickCard[]>();
  /** Who sits where. */
  public readonly names: InputSignal<Record<Place, string>> = input.required<Record<Place, string>>();

  protected readonly lying: Signal<LyingCard[]> = computed(() => {
    const winner: Place = this.cards().find((card: TrickCard) => card.isWinning)?.place ?? 'Me';

    return this.cards().map((card: TrickCard) => ({ ...card, from: PLACE_CLASSES[card.place], to: winner, by: this.names()[card.place] }));
  });
}
