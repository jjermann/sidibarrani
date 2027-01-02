import { Component, ElementRef, inject, signal, WritableSignal } from '@angular/core';
import { Deck } from '../api/types';
import { TEXTS } from '../texts/texts';
import { Decks } from './decks';
import { PlayingCardComponent } from './playing-card.component';

/** What one wants to see of a deck: a number, the three figures, and each suit once. */
const SAMPLE: string[] = ['spades-10', 'diamonds-king', 'clubs-queen', 'hearts-jack'];

/**
 * The decks to choose from, each as it looks in a hand. It leaves the lower edge of the screen free: during a game the own hand lies there and
 * changes at once.
 */
@Component({
  selector: 'app-deck-sheet',
  imports: [PlayingCardComponent],
  templateUrl: './deck-sheet.component.html',
  styleUrl: './deck-sheet.component.scss',
  host: {
    'class': 'window',
    'popover': 'auto',
    'role': 'dialog',
    'tabindex': '-1',
    'autofocus': '',
    '[attr.aria-label]': 'texts.settings.deck',
    '(beforetoggle)': 'follow($event)',
  },
})
export class DeckSheetComponent {
  private readonly host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly sample: string[] = SAMPLE;
  protected readonly decks: Decks = inject(Decks);
  /** Nobody has to load the pictures of a deck they do not look at. */
  protected readonly isOpen: WritableSignal<boolean> = signal(false);

  /** Not by a `popovertarget`: the menu it is opened from would then stay open, and lie over the own hand. */
  public show(): void {
    this.host.showPopover();
  }

  protected hide(): void {
    this.host.hidePopover();
  }

  protected follow(event: Event): void {
    this.isOpen.set((event as ToggleEvent).newState === 'open');
  }

  protected choose(deck: Deck): void {
    this.decks.chosen.set(deck.key);
  }
}
