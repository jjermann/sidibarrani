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
      <button type="button" class="option deck" (click)="lookAtDecks.emit()">
        <span>{{ texts.deck }}</span>
        <span class="deck__name">{{ decks.current()?.name }}</span>
      </button>
    }
  `,
  styles: `
    :host {
      display: grid;
      // minmax: a long name of a deck has to give way on a narrow phone, not push everything over the edge.
      grid-template-columns: minmax(0, 1fr);
      gap: 4px;
    }

    .deck {
      padding: 0;
      border: 0;
      background: none;
      font-weight: 400;
      text-align: left;

      &__name {
        flex: 1;
        overflow: hidden;
        color: var(--on-felt-soft);
        text-align: right;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      // An arrow onwards, drawn: a character would be read out.
      &::after {
        content: '';
        width: 0.45em;
        height: 0.45em;
        margin: 0 4px 0 -4px;
        border: solid var(--on-felt-soft);
        border-width: 2px 2px 0 0;
        rotate: 45deg;
      }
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
