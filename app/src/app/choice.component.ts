import { Component, computed, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';

export interface Choice {
  readonly value: string;
  readonly label: string;
}

/** A row with one of several values. It goes on showing what is in force until the server agrees: it may refuse. */
@Component({
  selector: 'app-choice',
  template: `
    <label class="option option--onwards">
      <span>{{ label() }}</span>
      <span class="option__value" aria-hidden="true">{{ inWords() }}</span>
      <select (change)="choose($event)">
        @for (choice of choices(); track choice.value) {
          <option [value]="choice.value" [selected]="choice.value === chosen()">{{ choice.label }}</option>
        }
      </select>
    </label>
  `,
})
export class ChoiceComponent {
  public readonly label: InputSignal<string> = input.required<string>();
  public readonly choices: InputSignal<Choice[]> = input.required<Choice[]>();
  public readonly chosen: InputSignal<string> = input.required<string>();
  public readonly picked: OutputEmitterRef<string> = output<string>();

  protected readonly inWords: Signal<string> = computed(
    () => this.choices().find((choice: Choice) => choice.value === this.chosen())?.label ?? '',
  );

  protected choose(event: Event): void {
    const list: HTMLSelectElement = event.target as HTMLSelectElement;
    const picked: string = list.value;
    list.value = this.chosen();
    this.picked.emit(picked);
  }
}

/** The values a text file has words for. */
export function choicesOf(words: Record<string, string>): Choice[] {
  return Object.entries(words).map(([value, label]: [string, string]) => ({ value, label }));
}
