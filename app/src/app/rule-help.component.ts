import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { RuleSet } from './api/types';
import { CardNames } from './cards/card-names';
import { Suits } from './cards/suits';
import { TypeIconComponent } from './cards/type-icon.component';
import { fill } from './texts/fill';
import { TEXTS } from './texts/texts';

/** The words of the game for somebody who hears them for the first time, as far as they count at this table. */
@Component({
  selector: 'app-rule-help',
  imports: [TypeIconComponent],
  template: `
    <details>
      <summary>{{ help.title }}</summary>
      <p>{{ help.bidding }}</p>
      <p>{{ help.result }}</p>
      <dl>
        <dt>{{ help.withTrump }}</dt>
        <dd>{{ trump() }}</dd>
        @if (rules()?.noTrumpGames !== false) {
          <dt><app-type-icon type="Obenabe" /> {{ names().types.Obenabe }}</dt>
          <dd>{{ help.Obenabe }}</dd>
          <dt><app-type-icon type="Undenufe" /> {{ names().types.Undenufe }}</dt>
          <dd>{{ help.Undenufe }}</dd>
        }
        @if (rules()?.doubling !== 'None') {
          <dt>{{ doubled.Sidi }}</dt>
          <dd>{{ sidi() }}</dd>
        }
        @if ((rules()?.doubling ?? 'SidiAndBarrani') === 'SidiAndBarrani') {
          <dt>{{ doubled.SidiAndBarrani }}</dt>
          <dd>{{ barrani() }}</dd>
        }
      </dl>
    </details>
  `,
  styles: `
    :host {
      --ink: var(--on-felt);

      display: block;
    }

    p,
    dl {
      margin: 0 4px 10px;
      line-height: 1.45;
    }

    dt {
      display: flex;
      gap: 6px;
      align-items: center;
      font-weight: 600;
    }

    dd {
      margin: 0 0 8px;
      color: var(--on-felt-soft);
    }
  `,
})
export class RuleHelpComponent {
  /** The rules of the table; without a table the house rules. */
  public readonly rules: InputSignal<RuleSet | null> = input<RuleSet | null>(null);

  protected readonly help: typeof TEXTS.rules.help = TEXTS.rules.help;
  protected readonly names: Signal<CardNames> = inject(Suits).names;
  protected readonly trump: Signal<string> = computed(() => fill(TEXTS.rules.help.trump, { jack: this.names().ranks.jack }));
  protected readonly doubled: typeof TEXTS.calls.doubled = TEXTS.calls.doubled;
  private readonly what: Signal<string> = computed(() => TEXTS.rules.help.multiplied[this.rules()?.multiplies ?? 'WholeResult']);
  protected readonly sidi: Signal<string> = computed(() => fill(TEXTS.rules.help.Sidi, { what: this.what() }));
  protected readonly barrani: Signal<string> = computed(() => fill(TEXTS.rules.help.Barrani, { what: this.what() }));
}
