import { Component, input, InputSignal, output, OutputEmitterRef, signal, WritableSignal } from '@angular/core';
import { RoomScreen } from '../api/types';
import { DeckSheetComponent } from '../cards/deck-sheet.component';
import { OwnSettingsComponent } from '../own-settings.component';
import { InviteComponent } from '../invite/invite.component';
import { RuleEditorComponent } from '../rules/rule-editor.component';
import { RuleHelpComponent } from '../rules/rule-help.component';
import { SubPageComponent } from '../sub-page.component';
import { TEXTS } from '../texts/texts';
import { PaceEditorComponent } from './pace-editor.component';

/**
 * What can be done during a game beside playing: ask friends to come for the next one, change the pace for everybody, sounds and cards for
 * oneself, look up the rules, and go.
 */
@Component({
  selector: 'app-table-menu',
  imports: [
    DeckSheetComponent,
    InviteComponent,
    OwnSettingsComponent,
    PaceEditorComponent,
    RuleEditorComponent,
    RuleHelpComponent,
    SubPageComponent,
  ],
  templateUrl: './table-menu.component.html',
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
  /** What opened it closes it again, at the same place. */
  protected readonly isOpen: WritableSignal<boolean> = signal(false);

  protected followMenu(event: Event): void {
    this.isOpen.set((event as ToggleEvent).newState === 'open');
    this.tellCover(event);
  }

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
