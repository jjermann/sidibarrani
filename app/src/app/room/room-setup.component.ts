import { Component, computed, inject, input, InputSignal, output, OutputEmitterRef, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, RoomScreen, RuleSet, SeatScreen } from '../api/types';
import { NameFieldComponent } from '../name-field.component';
import { PaceEditorComponent } from '../pace-editor.component';
import { RuleHelpComponent } from '../rule-help.component';
import { PLACE_CLASSES, seatName } from '../seats';
import { Me } from '../shared/me';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { InviteComponent } from './invite.component';
import { RuleEditorComponent } from './rule-editor.component';
import { ruleNews } from './rule-texts';

interface SeatRow extends SeatScreen {
  readonly title: string;
  readonly hint: string;
  readonly sitLabel: string;
  readonly removeLabel: string;
}

/** Before a game: who sits where, by which rules, and is everybody ready? For somebody who followed a link it is the invitation. */
@Component({
  selector: 'app-room-setup',
  imports: [InviteComponent, NameFieldComponent, PaceEditorComponent, RuleEditorComponent, RuleHelpComponent],
  templateUrl: './room-setup.component.html',
  styleUrl: './room-setup.component.scss',
})
export class RoomSetupComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly me: Me = inject(Me);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly left: OutputEmitterRef<void> = output();
  /** This person was given up, and is there again. */
  public readonly back: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly levels: AiLevel[] = Object.keys(TEXTS.levels) as AiLevel[];
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  protected readonly title: Signal<string> = computed(() => {
    const { isSeated, code, seats }: RoomScreen = this.room();
    const names: string[] = seats.filter((seat: SeatScreen) => seat.kind === 'Person').map(seatName);

    return isSeated
      ? fill(TEXTS.setup.title, { code })
      : names.length === 0
        ? TEXTS.setup.nobodyThere
        : fill(names.length === 1 ? TEXTS.setup.invitation : TEXTS.setup.invitationOfMany, { names: listed(names) });
  });
  protected readonly seats: Signal<SeatRow[]> = computed(() =>
    this.room().seats.map((seat: SeatScreen) => ({
      ...seat,
      title: seatName(seat),
      hint: seat.isMe
        ? TEXTS.setup.you
        : seat.isLeftByMe
          ? TEXTS.setup.yourSeat
          : seat.kind === 'Ai'
            ? TEXTS.common.ai
            : seat.kind === 'Person' && !seat.isPresent
              ? TEXTS.setup.away
              : '',
      sitLabel: seat.isLeftByMe ? TEXTS.setup.goOn : seat.kind === 'Ai' ? TEXTS.setup.takeOver : TEXTS.setup.sitHere,
      removeLabel: fill(TEXTS.setup.remove, { name: seatName(seat) }),
    })),
  );
  /** Somebody new, and there is a seat for them. */
  protected readonly canJoin: Signal<boolean> = computed(
    () => !this.room().isSeated && this.room().seats.some((seat: SeatScreen) => seat.canSit),
  );

  protected readonly isAway: Signal<boolean> = computed(() => this.room().seats.some((seat: SeatScreen) => seat.isMe && !seat.isPresent));
  private readonly changes: Signal<string> = ruleNews(this.room);
  /** What somebody else has changed about the rules, for those who have to agree to them. */
  protected readonly news: Signal<string> = computed(() => (this.room().canChangeRules && !this.isAway() ? this.changes() : ''));
  protected readonly status: Signal<string> = computed(() => {
    const room: RoomScreen = this.room();

    if (!room.isSeated) {
      return !room.isPlaying ? TEXTS.setup.seatFirst : this.canJoin() ? TEXTS.setup.joinRunning : TEXTS.setup.allSeatsTaken;
    }

    return this.isAway()
      ? TEXTS.setup.givenUp
      : !room.canGetReady
        ? TEXTS.setup.fromNextRound
        : room.hasFreeSeat
          ? TEXTS.setup.waitForSeats
          : room.isPlaying && !room.isReady
            ? TEXTS.setup.nextRound
            : room.waitingFor.length > 0
              ? fill(TEXTS.setup.waitForOthers, { names: room.waitingFor.join(', ') })
              : '';
  });

  protected async sit(seat: number): Promise<void> {
    const name: string | null = this.me.nameOrAsk();

    if (name !== null) {
      await this.api.sit(this.room().code, name, seat);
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

  /** Somebody new does not see the table, but may be the only one who is left there. */
  protected async standIn(seat: number): Promise<void> {
    await this.api.standIn(this.room().code, seat);
  }

  protected async clear(seat: number): Promise<void> {
    await this.api.clearSeat(this.room().code, seat);
  }

  protected async changeRules(rules: RuleSet): Promise<void> {
    await this.api.changeRules(this.room().code, rules);
  }

  protected async toggleReady(): Promise<void> {
    const { code, isReady, rules }: RoomScreen = this.room();
    await this.api.getReady(code, !isReady, rules);
  }

  protected async leave(): Promise<void> {
    if (!this.room().isSeated || (await this.api.leave(this.room().code))) {
      this.left.emit();
    }
  }
}

/** `Anna`, `Anna und Beat`, `Anna, Beat und Carla`. */
function listed(names: string[]): string {
  return names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')}${TEXTS.common.and}${names.at(-1) ?? ''}`;
}
