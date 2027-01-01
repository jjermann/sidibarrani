import { Component, computed, inject, output, OutputEmitterRef, Signal } from '@angular/core';
import { Decks } from './cards/decks';
import { Sounds } from './shared/sounds';
import { TEXTS } from './texts/texts';

/** What concerns nobody else, at the start as during a game: sounds and cards. It stays in this browser. */
@Component({
  selector: 'app-own-settings',
  template: `
    <label class="option">
      <span>{{ texts.sounds }}</span>
      <input type="checkbox" role="switch" [checked]="hasSounds()" (change)="toggleSounds()" />
    </label>
    @if (hasChoice()) {
      <button type="button" class="option option--onwards" (click)="lookAtDecks.emit()">
        <span>{{ texts.deck }}</span>
        <span class="option__value">{{ decks.current()?.name }}</span>
      </button>
    }
  `,
})
export class OwnSettingsComponent {
  private readonly sounds: Sounds = inject(Sounds);

  /** This person wants to see the decks to choose from. */
  public readonly lookAtDecks: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS.settings = TEXTS.settings;
  protected readonly decks: Decks = inject(Decks);
  protected readonly hasChoice: Signal<boolean> = computed(() => this.decks.available().length > 1);
  protected readonly hasSounds: Signal<boolean> = this.sounds.isOn;

  protected toggleSounds(): void {
    this.sounds.isOn.update((isOn: boolean) => !isOn);
  }
}
