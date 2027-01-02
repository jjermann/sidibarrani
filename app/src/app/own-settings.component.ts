import { Component, computed, inject, output, OutputEmitterRef, Signal } from '@angular/core';
import { Decks } from './cards/decks';
import { Sounds } from './shared/sounds';
import { TEXTS } from './texts/texts';

/** What concerns nobody else, at the start as during a game: sounds and cards. It stays in this browser. */
@Component({
  selector: 'app-own-settings',
  templateUrl: './own-settings.component.html',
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
