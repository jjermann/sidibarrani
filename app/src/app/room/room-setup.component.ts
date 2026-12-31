import { Component, computed, inject, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, RoomScreen, RuleSet, SeatScreen } from '../api/types';
import { PaceEditorComponent } from '../pace-editor.component';
import { PLACE_CLASSES, seatName } from '../seats';
import { Me } from '../shared/me';
import { Notices } from '../shared/notices';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { RuleEditorComponent } from './rule-editor.component';

interface SeatRow extends SeatScreen {
  readonly title: string;
  readonly hint: string;
  readonly removeLabel: string;
}

/** Before a game: who sits where, by which rules, and is everybody ready? */
@Component({
  selector: 'app-room-setup',
  imports: [PaceEditorComponent, RuleEditorComponent],
  templateUrl: './room-setup.component.html',
  styleUrl: './room-setup.component.scss',
})
export class RoomSetupComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly me: Me = inject(Me);
  private readonly notices: Notices = inject(Notices);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly left: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly levels: AiLevel[] = Object.keys(TEXTS.levels) as AiLevel[];
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  protected readonly title: Signal<string> = computed(() => fill(TEXTS.setup.title, { code: this.room().code }));
  protected readonly seats: Signal<SeatRow[]> = computed(() =>
    this.room().seats.map((seat: SeatScreen) => ({
      ...seat,
      title: seatName(seat),
      hint: seat.isMe
        ? TEXTS.setup.you
        : seat.kind === 'Ai'
          ? TEXTS.common.ai
          : seat.kind === 'Person' && !seat.isPresent
            ? TEXTS.setup.away
            : '',
      removeLabel: fill(TEXTS.setup.remove, { name: seatName(seat) }),
    })),
  );
  protected readonly status: Signal<string> = computed(() => {
    const room: RoomScreen = this.room();

    return !room.isSeated
      ? TEXTS.setup.seatFirst
      : room.hasFreeSeat
        ? TEXTS.setup.waitForSeats
        : room.waitingFor.length > 0
          ? fill(TEXTS.setup.waitForOthers, { names: room.waitingFor.join(', ') })
          : '';
  });

  protected async sit(seat: number): Promise<void> {
    const name: string = this.me.name().trim() || (prompt(TEXTS.lobby.name) ?? '').trim();

    if (await this.api.sit(this.room().code, name, seat)) {
      this.me.name.set(name);
    }
  }

  protected async putAi(seat: number, level: AiLevel): Promise<void> {
    await this.api.putAi(this.room().code, seat, level);
  }

  protected async changeLevel(seat: number, event: Event): Promise<void> {
    await this.putAi(seat, (event.target as HTMLSelectElement).value as AiLevel);
  }

  protected async fillWithAi(): Promise<void> {
    await this.api.fillWithAi(this.room().code);
  }

  protected async clear(seat: number): Promise<void> {
    await this.api.clearSeat(this.room().code, seat);
  }

  protected async changeRules(rules: RuleSet): Promise<void> {
    await this.api.changeRules(this.room().code, rules);
  }

  protected async toggleReady(): Promise<void> {
    await this.api.getReady(this.room().code, !this.room().isReady);
  }

  protected async leave(): Promise<void> {
    if (this.room().isSeated) {
      await this.api.leave(this.room().code);
    }

    this.left.emit();
  }

  protected async share(): Promise<void> {
    const url: string = location.href;

    if ('share' in navigator && matchMedia('(pointer: coarse)').matches) {
      await navigator.share({ title: TEXTS.common.appName, text: TEXTS.setup.shareText, url }).catch(() => undefined);
    } else {
      await navigator.clipboard.writeText(url);
      this.notices.show(TEXTS.setup.copied);
    }
  }
}
