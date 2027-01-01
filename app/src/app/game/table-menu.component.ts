import { Component, input, InputSignal, output, OutputEmitterRef } from '@angular/core';
import { RoomScreen } from '../api/types';
import { DeckSheetComponent } from '../cards/deck-sheet.component';
import { OwnSettingsComponent } from '../own-settings.component';
import { InviteComponent } from '../room/invite.component';
import { RuleEditorComponent } from '../room/rule-editor.component';
import { RuleHelpComponent } from '../rule-help.component';
import { TEXTS } from '../texts/texts';
import { PaceEditorComponent } from './pace-editor.component';

/**
 * What can be done during a game beside playing: ask friends to come, change the pace for everybody, sounds and cards for oneself, look up the
 * rules, and go.
 */
@Component({
  selector: 'app-table-menu',
  imports: [DeckSheetComponent, InviteComponent, OwnSettingsComponent, PaceEditorComponent, RuleEditorComponent, RuleHelpComponent],
  templateUrl: './table-menu.component.html',
  styleUrl: './table-menu.component.scss',
})
export class TableMenuComponent {
  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  /** To give the seat back. */
  public readonly leave: OutputEmitterRef<void> = output();
  /** To the start page, where the way back to this table is. */
  public readonly home: OutputEmitterRef<void> = output();
  /** Whether the menu, or what it has opened, lies over the table. */
  public readonly covers: OutputEmitterRef<boolean> = output<boolean>();

  protected readonly texts: typeof TEXTS = TEXTS;

  protected tellCover(event: Event): void {
    this.covers.emit((event as ToggleEvent).newState === 'open');
  }

  /** The menu that led to the decks is closed by then, so whoever uses keys goes on from its button. */
  protected followDecks(event: Event, opener: HTMLButtonElement): void {
    this.tellCover(event);

    if ((event as ToggleEvent).newState === 'closed') {
      opener.focus();
    }
  }
}
