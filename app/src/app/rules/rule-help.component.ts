import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { RuleSet } from '../api/types';
import { CardNames } from '../cards/card-names';
import { Suits } from '../cards/suits';
import { TypeIconComponent } from '../cards/type-icon.component';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

/** The words of the game for somebody who hears them for the first time, as far as they count at this table. */
@Component({
  selector: 'app-rule-help',
  imports: [TypeIconComponent],
  templateUrl: './rule-help.component.html',
  styleUrl: './rule-help.component.scss',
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
