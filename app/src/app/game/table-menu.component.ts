import { Component, inject, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { RoomScreen } from '../api/types';
import { DeckSelectComponent } from '../cards/deck-select.component';
import { PaceEditorComponent } from '../pace-editor.component';
import { RuleEditorComponent } from '../room/rule-editor.component';
import { RuleHelpComponent } from '../rule-help.component';
import { Sounds } from '../shared/sounds';
import { TEXTS } from '../texts/texts';

/** What can be changed during a game: the pace for everybody, sounds and cards for this browser. And the rules, to look them up. */
@Component({
  selector: 'app-table-menu',
  imports: [DeckSelectComponent, PaceEditorComponent, RuleEditorComponent, RuleHelpComponent],
  templateUrl: './table-menu.component.html',
  styleUrl: './table-menu.component.scss',
})
export class TableMenuComponent {
  private readonly sounds: Sounds = inject(Sounds);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly leave: OutputEmitterRef<void> = output();
  /** Whether the menu lies over the table. */
  public readonly covers: OutputEmitterRef<boolean> = output<boolean>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly hasSounds: Signal<boolean> = this.sounds.isOn;

  protected tellCover(event: Event): void {
    this.covers.emit((event as ToggleEvent).newState === 'open');
  }

  protected toggleSounds(): void {
    this.sounds.isOn.update((isOn: boolean) => !isOn);
  }
}
