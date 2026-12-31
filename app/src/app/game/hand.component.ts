import { Component, computed, input, InputSignal, linkedSignal, output, OutputEmitterRef, Signal, WritableSignal } from '@angular/core';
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
    <p class="hint" aria-live="polite">{{ lifted() === null ? '' : texts.table.tapAgain }}</p>
  `,
  styleUrl: './hand.component.scss',
  host: { 'role': 'group', '[attr.aria-label]': 'texts.table.hand' },
})
export class HandComponent {
  public readonly hand: InputSignal<HandCard[]> = input.required<HandCard[]>();
  public readonly isMyTurn: InputSignal<boolean> = input.required<boolean>();
  /** The answer that plays the card. */
  public readonly played: OutputEmitterRef<number> = output<number>();

  protected readonly texts: typeof TEXTS = TEXTS;
  private readonly turn: Signal<string> = computed(() => `${String(this.isMyTurn())} ${this.hand().length}`);
  // Falls back when the turn or the hand changes, not with every view.
  protected readonly lifted: WritableSignal<string | null> = linkedSignal<unknown, string | null>({
    source: this.turn,
    computation: () => null,
  });

  protected touch(card: HandCard): void {
    if (card.answer !== null && (this.lifted() === card.card || matchMedia('(hover: hover)').matches)) {
      this.lifted.set(null);
      this.played.emit(card.answer);
    } else {
      this.lifted.set(card.card);
    }
  }
}
