import { Component, inject, output, OutputEmitterRef, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Notices } from '../shared/notices';
import { TEXTS } from '../texts/texts';

const CODE_LENGTH: number = 6;

/** For a code that somebody has read out. With its last character the table is looked for. */
@Component({
  selector: 'app-code-field',
  template: `
    <label class="field">
      <span>{{ texts.code }}</span>
      <input
        type="text"
        autocomplete="off"
        autocapitalize="characters"
        spellcheck="false"
        aria-describedby="code-unknown"
        [maxLength]="length"
        [attr.aria-invalid]="isUnknown()"
        [placeholder]="texts.codePlaceholder"
        (input)="look($event)"
      />
    </label>
    <p id="code-unknown" class="problem" role="alert">{{ isUnknown() ? texts.codeUnknown : '' }}</p>
  `,
  styles: `
    input {
      text-transform: uppercase;

      &::placeholder {
        text-transform: none;
      }
    }
  `,
})
export class CodeFieldComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly notices: Notices = inject(Notices);

  /** There is a table with this code. */
  public readonly found: OutputEmitterRef<string> = output<string>();

  protected readonly texts: typeof TEXTS.start = TEXTS.start;
  protected readonly length: number = CODE_LENGTH;
  protected readonly isUnknown: WritableSignal<boolean> = signal(false);

  protected async look(event: Event): Promise<void> {
    const code: string = (event.target as HTMLInputElement).value.trim().toUpperCase();
    this.isUnknown.set(false);

    if (code.length < CODE_LENGTH) {
      return;
    }

    try {
      const isThere: boolean = (await this.api.find(code)) !== null;
      this.isUnknown.set(!isThere);

      if (isThere) {
        this.found.emit(code);
      }
    } catch {
      this.notices.show(TEXTS.errors.noConnection);
    }
  }
}
