import { Component, inject, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { Deck, RoomScreen } from '../api/types';
import { Decks } from '../cards/decks';
import { PaceEditorComponent } from '../pace-editor.component';
import { Sounds } from '../shared/sounds';
import { TEXTS } from '../texts/texts';

/** What can be changed during a game: the pace for everybody, sounds and cards for this browser. The browser closes it by itself. */
@Component({
  selector: 'app-table-menu',
  imports: [PaceEditorComponent],
  templateUrl: './table-menu.component.html',
  styleUrl: './table-menu.component.scss',
})
export class TableMenuComponent {
  private readonly decks: Decks = inject(Decks);
  private readonly sounds: Sounds = inject(Sounds);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly leave: OutputEmitterRef<void> = output();
  /** Whether the menu lies over the table. */
  public readonly covers: OutputEmitterRef<boolean> = output<boolean>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly deckChoices: Signal<Deck[]> = this.decks.available;
  protected readonly deck: Signal<string | null> = this.decks.current;
  protected readonly hasSounds: Signal<boolean> = this.sounds.isOn;

  protected tellCover(event: Event): void {
    this.covers.emit((event as ToggleEvent).newState === 'open');
  }

  protected chooseDeck(event: Event): void {
    this.decks.chosen.set((event.target as HTMLSelectElement).value);
  }

  protected toggleSounds(): void {
    this.sounds.isOn.update((isOn: boolean) => !isOn);
  }
}
