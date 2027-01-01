import { Component, computed, inject, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, CheckedRules, RulesChange, RuleSet } from '../api/types';
import { Choice, ChoiceComponent, choicesOf } from '../choice.component';
import { RuleEditorComponent } from '../room/rule-editor.component';
import { levelOfAll } from '../seats';
import { ChosenRules, Me } from '../shared/me';
import { TEXTS } from '../texts/texts';

/** What a new game of this person begins with: how well the AIs play, and the rules. A table may change both for itself. */
@Component({
  selector: 'app-new-game-settings',
  imports: [ChoiceComponent, RuleEditorComponent],
  template: `
    <section class="box">
      <h2 class="box__title">{{ texts.settings.newGames }}</h2>
      <app-choice [label]="texts.setup.level" [choices]="levels()" [chosen]="level() ?? ''" (picked)="chooseLevel($event)" />
      <app-rule-editor [rules]="own()" [preset]="me.rules().preset" [isEditable]="true" (changed)="changeRules($event)" />
    </section>
  `,
})
export class NewGameSettingsComponent {
  private readonly api: RoomApi = inject(RoomApi);
  protected readonly me: Me = inject(Me);

  protected readonly texts: typeof TEXTS = TEXTS;
  /** How well all AIs play, or null if each has a level of its own, as somebody may have chosen it at a table before. */
  protected readonly level: Signal<AiLevel | null> = computed(() => levelOfAll(this.me.levels().slice(1)));
  protected readonly levels: Signal<Choice[]> = computed(() => [
    ...choicesOf(TEXTS.levels),
    ...(this.level() === null ? [{ value: '', label: TEXTS.setup.levelsDiffer }] : []),
  ]);
  protected readonly own: Signal<RuleSet | null> = computed(() => (this.me.rules().preset === 'Custom' ? this.me.rules().rules : null));

  protected chooseLevel(chosen: string): void {
    this.me.levels.update((levels: AiLevel[]) => levels.map(() => chosen as AiLevel));
  }

  protected async changeRules(change: RulesChange): Promise<void> {
    const checked: CheckedRules | null = await this.api.checkRules(change);

    if (checked !== null) {
      const { preset, rules }: CheckedRules = checked;
      this.me.rules.update((chosen: ChosenRules) => ({ preset, rules: preset === 'Custom' ? rules : chosen.rules }));
    }
  }
}
