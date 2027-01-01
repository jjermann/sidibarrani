import { Component, input, InputSignal, output, OutputEmitterRef } from '@angular/core';
import { HandCard } from '../api/types';
import { PlayingCardComponent } from '../cards/playing-card.component';
import { TEXTS } from '../texts/texts';

/**
 * The own cards as a fan. With a finger the first tap lifts a card and the second plays it: on a phone the cards are narrow,
 * and a wrong card cannot be taken back. With a mouse one click is enough.
 */
@Component({
  selector: 'app-hand',
  imports: [PlayingCardComponent],
  template: `
    <div class="hand">
      @for (card of hand(); track card.card) {
        <button
          type="button"
          class="handCard"
          [class.handCard--blocked]="isMyTurn() && card.answer === null"
          [class.handCard--lifted]="lifted() === card.card"
          [disabled]="card.answer === null"
          (click)="touch(card)"
        >
          <app-playing-card [code]="card.card" />
        </button>
      }
    </div>
  `,
  styleUrl: './hand.component.scss',
  host: { 'role': 'group', '[attr.aria-label]': 'texts.table.hand' },
})
export class HandComponent {
  public readonly hand: InputSignal<HandCard[]> = input.required<HandCard[]>();
  public readonly isMyTurn: InputSignal<boolean> = input.required<boolean>();
  /** The card that was touched once, or null. */
  public readonly lifted: InputSignal<string | null> = input.required<string | null>();
  public readonly lift: OutputEmitterRef<string | null> = output<string | null>();
  /** The answer that plays the card. */
  public readonly played: OutputEmitterRef<number> = output<number>();

  protected readonly texts: typeof TEXTS = TEXTS;

  protected touch(card: HandCard): void {
    const isMeant: boolean = this.lifted() === card.card || matchMedia('(hover: hover)').matches;

    if (card.answer !== null && isMeant) {
      this.lift.emit(null);
      this.played.emit(card.answer);
    } else {
      this.lift.emit(card.card);
    }
  }
}
