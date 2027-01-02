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
  template: `
    <main class="page">
      <app-page-head [title]="texts.settings.title" [backTo]="texts.common.toStart" (back)="goHome()" />
      <section class="box">
        <h2 class="box__title">{{ texts.settings.forMe }}</h2>
        @if (isShared) {
          <app-name-field />
        }
        <app-own-settings (lookAtDecks)="decks.show()" />
      </section>
      <app-new-game-settings />
    </main>
    <app-deck-sheet #decks />
  `,
})
export class SettingsPage {
  private readonly router: Router = inject(Router);

  protected readonly texts: typeof TEXTS = TEXTS;
  /** In the half for playing alone nobody reads the name. */
  protected readonly isShared: boolean = inject(Line).isShared;

  protected goHome(): void {
    void this.router.navigate(['/']);
  }
}
