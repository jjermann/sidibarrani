import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Line } from '../api/line';
import { DeckSheetComponent } from '../cards/deck-sheet.component';
import { NameFieldComponent } from '../name-field.component';
import { OwnSettingsComponent } from '../own-settings.component';
import { PageHeadComponent } from '../page-head.component';
import { TEXTS } from '../texts/texts';
import { NewGameSettingsComponent } from './new-game-settings.component';

/** What belongs to this person, whatever they play. Every change counts at once. */
@Component({
  selector: 'app-settings-page',
  imports: [DeckSheetComponent, NameFieldComponent, NewGameSettingsComponent, OwnSettingsComponent, PageHeadComponent],
  templateUrl: './settings.page.html',
})
export class SettingsPage {
  private readonly router: Router = inject(Router);

  protected readonly texts: typeof TEXTS = TEXTS;
  /** In the offline half nobody reads the name. */
  protected readonly isShared: boolean = inject(Line).isShared;

  protected goHome(): void {
    void this.router.navigate(['/']);
  }
}
