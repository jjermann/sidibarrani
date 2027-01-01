import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Pace, Speed } from '../api/types';
import { chosenIn } from '../shared/chosen';
import { Me } from '../shared/me';
import { TEXTS } from '../texts/texts';

interface SpeedOption {
  readonly value: Speed;
  readonly label: string;
}

const SPEEDS: SpeedOption[] = (Object.keys(TEXTS.pace.speeds) as Speed[]).map((value: Speed) => ({
  value,
  label: TEXTS.pace.speeds[value],
}));

/** The pace of the table and its counting aid, for everybody at it. No rule of the game, so it can also change in the middle of one. */
@Component({
  selector: 'app-pace-editor',
  template: `
    <label class="option">
      <span>{{ texts.pace.title }}</span>
      <select (change)="chooseSpeed($event)">
        @for (speed of speeds; track speed.value) {
          <option [value]="speed.value" [selected]="speed.value === chosen()">{{ speed.label }}</option>
        }
      </select>
    </label>
    <label class="option">
      <span>{{ texts.pace.clearByHand }}</span>
      <input type="checkbox" role="switch" [checked]="pace().clearByHand" (change)="toggleClearByHand()" />
    </label>
    <div>
      <label class="option">
        <span>{{ texts.pace.countAlong }}</span>
        <input
          type="checkbox"
          role="switch"
          aria-describedby="count-along-hint"
          [checked]="pace().countAlong"
          (change)="toggleCountAlong()"
        />
      </label>
      <p id="count-along-hint">{{ texts.pace.countAlongHint }}</p>
    </div>
  `,
  styles: `
    :host {
      display: grid;
      gap: 4px;
    }

    p {
      color: var(--on-felt-soft);
      font-size: 0.9rem;
    }
  `,
})
export class PaceEditorComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly me: Me = inject(Me);

  /** The code of the table. */
  public readonly code: InputSignal<string> = input.required<string>();
  public readonly pace: InputSignal<Pace> = input.required<Pace>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly speeds: SpeedOption[] = SPEEDS;
  protected readonly chosen: Signal<Speed> = computed(() => this.pace().speed);

  protected async chooseSpeed(event: Event): Promise<void> {
    await this.change({ speed: chosenIn(event, this.chosen()) as Speed });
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
