import { Component, inject, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { RoomScreen } from '../api/types';
import { DeckSelectComponent } from '../cards/deck-select.component';
import { InviteComponent } from '../room/invite.component';
import { RuleEditorComponent } from '../room/rule-editor.component';
import { RuleHelpComponent } from '../rule-help.component';
import { Sounds } from '../shared/sounds';
import { TEXTS } from '../texts/texts';
import { PaceEditorComponent } from './pace-editor.component';

/**
 * What can be done during a game beside playing: ask friends to come, change the pace for everybody, sounds and cards for this browser,
 * look up the rules, and go.
 */
@Component({
  selector: 'app-table-menu',
  imports: [DeckSelectComponent, InviteComponent, PaceEditorComponent, RuleEditorComponent, RuleHelpComponent],
  templateUrl: './table-menu.component.html',
  styleUrl: './table-menu.component.scss',
})
export class TableMenuComponent {
  private readonly sounds: Sounds = inject(Sounds);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  /** To give the seat back. */
  public readonly leave: OutputEmitterRef<void> = output();
  /** To the start page, where the way back to this table is. */
  public readonly home: OutputEmitterRef<void> = output();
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
