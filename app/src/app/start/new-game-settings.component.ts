import { Component, computed, inject, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, CheckedRules, RulesChange, RuleSet } from '../api/types';
import { RuleEditorComponent } from '../room/rule-editor.component';
import { levelOfAll } from '../seats';
import { ChosenRules, Me } from '../shared/me';
import { TEXTS } from '../texts/texts';

/** What a new game of this person begins with: how well the AIs play, and the rules. A table may change both for itself. */
@Component({
  selector: 'app-new-game-settings',
  imports: [RuleEditorComponent],
  template: `
    <p class="hint">{{ texts.settings.newGames }}</p>
    <label class="option">
      <span>{{ texts.setup.level }}</span>
      <select (change)="chooseLevel($event)">
        @for (option of levels; track option) {
          <option [value]="option" [selected]="option === level()">{{ texts.levels[option] }}</option>
        }
        @if (level() === null) {
          <option value="" selected>{{ texts.setup.levelsDiffer }}</option>
        }
      </select>
    </label>
    <app-rule-editor [rules]="own()" [preset]="me.rules().preset" [isEditable]="true" (changed)="changeRules($event)" />
  `,
  styles: `
    :host {
      display: grid;
      grid-template-columns: minmax(0, 1fr);
      gap: 8px;
      padding-top: 12px;
      border-top: 1px solid var(--line);
    }

    .hint {
      color: var(--on-felt-soft);
      font-size: 0.9rem;
    }
  `,
})
export class NewGameSettingsComponent {
  private readonly api: RoomApi = inject(RoomApi);
  protected readonly me: Me = inject(Me);

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly levels: AiLevel[] = Object.keys(TEXTS.levels) as AiLevel[];
  /** How well all AIs play, or null if each has a level of its own, as somebody may have chosen it at a table before. */
  protected readonly level: Signal<AiLevel | null> = computed(() => levelOfAll(this.me.levels().slice(1)));
  protected readonly own: Signal<RuleSet | null> = computed(() => (this.me.rules().preset === 'Custom' ? this.me.rules().rules : null));

  protected chooseLevel(event: Event): void {
    const chosen: AiLevel = (event.target as HTMLSelectElement).value as AiLevel;
    this.me.levels.update((levels: AiLevel[]) => levels.map(() => chosen));
  }

  protected async changeRules(change: RulesChange): Promise<void> {
    const checked: CheckedRules | null = await this.api.checkRules(change);

    if (checked !== null) {
      const { preset, rules }: CheckedRules = checked;
      this.me.rules.update((chosen: ChosenRules) => ({ preset, rules: preset === 'Custom' ? rules : chosen.rules }));
    }
  }
}
