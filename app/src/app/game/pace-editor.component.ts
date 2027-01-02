import { Component, inject, input, InputSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Pace, Speed } from '../api/types';
import { Choice, ChoiceComponent, choicesOf } from '../choice.component';
import { Me } from '../shared/me';
import { TEXTS } from '../texts/texts';

/** The pace of the table and its counting aid, for everybody at it. No rule of the game, so it can also change in the middle of one. */
@Component({
  selector: 'app-pace-editor',
  imports: [ChoiceComponent],
  templateUrl: './pace-editor.component.html',
})
export class PaceEditorComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly me: Me = inject(Me);

  /** The code of the table. */
  public readonly code: InputSignal<string> = input.required<string>();
  public readonly pace: InputSignal<Pace> = input.required<Pace>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly speeds: Choice[] = choicesOf(TEXTS.pace.speeds);

  protected async chooseSpeed(speed: string): Promise<void> {
    await this.change({ speed: speed as Speed });
  }

  protected async toggleClearByHand(): Promise<void> {
    await this.change({ clearByHand: !this.pace().clearByHand });
  }

  protected async toggleCountAlong(): Promise<void> {
    await this.change({ countAlong: !this.pace().countAlong });
  }

  private async change(change: Partial<Pace>): Promise<void> {
    const pace: Pace = { ...this.pace(), ...change };

    if (await this.api.changePace(this.code(), pace)) {
      this.me.pace.set(pace);
    }
  }
}
