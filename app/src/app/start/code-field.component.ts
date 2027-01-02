import { Component, inject, output, OutputEmitterRef, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Notices } from '../shared/notices';
import { TEXTS } from '../texts/texts';

const CODE_LENGTH: number = 6;

/** For a code that somebody has read out. With its last character the table is looked for. */
@Component({
  selector: 'app-code-field',
  templateUrl: './code-field.component.html',
  styleUrl: './code-field.component.scss',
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
