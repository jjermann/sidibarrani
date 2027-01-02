import { Component, computed, inject, input, InputSignal, output, OutputEmitterRef, Signal, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { RoomScreen, RuleCatalogScreen, RuleOption, RulesChange, RuleSet } from '../api/types';
import { Choice, ChoiceComponent } from '../choice.component';
import { Me } from '../shared/me';
import { SubPageComponent } from '../sub-page.component';
import { TEXTS } from '../texts/texts';
import { ownRulesInWords, RuleKey, valueText } from './rule-texts';

interface RuleRow {
  readonly key: RuleKey;
  readonly label: string;
  readonly isNumber: boolean;
  /** Empty for a setting that is on or off. */
  readonly options: Choice[];
  readonly value: string;
  /** The value in words. */
  readonly text: string;
  readonly isOn: boolean;
}

interface RuleGroup {
  readonly title: string;
  readonly rows: RuleRow[];
}

/**
 * The settings of the table: a preset or one's own ones with one touch, each of them behind "adjust"; or only to read. Which ones there are,
 * the server says.
 */
@Component({
  selector: 'app-rule-editor',
  imports: [ChoiceComponent, SubPageComponent],
  templateUrl: './rule-editor.component.html',
  styleUrl: './rule-editor.component.scss',
})
export class RuleEditorComponent {
  private readonly me: Me = inject(Me);
  private readonly catalog: WritableSignal<RuleCatalogScreen | null> = signal<RuleCatalogScreen | null>(null);

  /** The values, or null for those of the preset. */
  public readonly rules: InputSignal<RuleSet | null> = input.required<RuleSet | null>();
  public readonly preset: InputSignal<RoomScreen['preset']> = input.required<RoomScreen['preset']>();
  public readonly isEditable: InputSignal<boolean> = input.required<boolean>();
  public readonly changed: OutputEmitterRef<RulesChange> = output<RulesChange>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly meaning: Signal<string> = computed(() => {
    const preset: RoomScreen['preset'] = this.preset();
    const catalog: RuleCatalogScreen | null = this.catalog();

    const rules: RuleSet | null = this.inForce();

    return preset !== 'Custom' ? TEXTS.rules.meanings[preset] : catalog === null || rules === null ? '' : ownRulesInWords(rules, catalog);
  });
  private readonly inForce: Signal<RuleSet | null> = computed(
    () => this.rules() ?? (this.preset() === 'Published' ? this.catalog()?.published : this.catalog()?.house) ?? null,
  );
  protected readonly groups: Signal<RuleGroup[]> = computed(() => {
    const rules: RuleSet | null = this.inForce();

    if (rules === null) {
      return [];
    }

    const options: RuleOption[] = this.catalog()?.settings ?? [];
    const groups: RuleOption['group'][] = [...new Set(options.map((option: RuleOption) => option.group))];

    return groups.map((group: RuleOption['group']) => ({
      title: TEXTS.rules.groups[group],
      rows: options.filter((option: RuleOption) => option.group === group).map((option: RuleOption) => rowOf(option, rules)),
    }));
  });

  public constructor() {
    void inject(RoomApi)
      .rules()
      .then((catalog: RuleCatalogScreen | null) => {
        this.catalog.set(catalog);
      });
  }

  protected choose(preset: 'house' | 'published'): void {
    const rules: RuleSet | undefined = this.catalog()?.[preset];

    if (rules !== undefined) {
      this.change(rules);
    }
  }

  /** Back to the own rules. Whoever has none yet makes them by changing something, so the settings open. */
  protected chooseOwn(settings: SubPageComponent): void {
    const own: RuleSet | null = this.me.rules().rules;

    if (own === null || this.preset() === 'Custom') {
      settings.open();
    } else {
      this.change(own);
    }
  }

  // It shows what is in force until the server says otherwise: it may refuse.
  protected toggle(row: RuleRow, event: Event): void {
    (event.target as HTMLInputElement).checked = row.isOn;
    this.change({ [row.key]: !row.isOn });
  }

  protected select(row: RuleRow, value: string): void {
    this.change({ [row.key]: row.isNumber ? Number(value) : value });
  }

  private change(rules: Partial<RuleSet>): void {
    const before: RuleSet | null = this.inForce();

    if (before !== null) {
      this.changed.emit({ before, after: { ...before, ...rules } });
    }
  }
}

function rowOf(option: RuleOption, rules: RuleSet): RuleRow {
  const key: RuleKey = option.key as RuleKey;
  const value: RuleSet[RuleKey] = rules[key];

  return {
    key,
    label: TEXTS.rules.names[key],
    isNumber: option.isNumber,
    options: option.options.map((choice: string) => ({ value: choice, label: valueText(key, choice as RuleSet[RuleKey], rules) })),
    value: String(value),
    text: valueText(key, value, rules),
    isOn: value === true,
  };
}
