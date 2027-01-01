import { Component, computed, inject, input, InputSignal, output, OutputEmitterRef, Signal, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, RoomScreen, RuleSet, SeatScreen } from '../api/types';
import { NameFieldComponent } from '../name-field.component';
import { RuleHelpComponent } from '../rule-help.component';
import { levelOfAll, PLACE_CLASSES } from '../seats';
import { chosenIn } from '../shared/chosen';
import { Me } from '../shared/me';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { InviteComponent } from './invite.component';
import { RuleEditorComponent } from './rule-editor.component';
import { ruleNews } from './rule-texts';

interface SeatRow extends SeatScreen {
  /** As long as friends may still come, a free seat is free, and not that of an AI. */
  readonly isOpen: boolean;
  readonly title: string;
  readonly hint: string;
  readonly removeLabel: string;
}

/**
 * The table before a game, alone or with friends: who sits where, how well the AIs play, by which rules, and then it begins. For somebody
 * who followed a link it is the invitation.
 */
@Component({
  selector: 'app-room-setup',
  imports: [InviteComponent, NameFieldComponent, RuleEditorComponent, RuleHelpComponent],
  templateUrl: './room-setup.component.html',
  styleUrl: './room-setup.component.scss',
})
export class RoomSetupComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly me: Me = inject(Me);

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  /** This person wants to give their seat back. */
  public readonly leave: OutputEmitterRef<void> = output();
  /** To the start page; whoever has a seat keeps it. */
  public readonly home: OutputEmitterRef<void> = output();
  /** This person was given up, and is there again. */
  public readonly back: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly levels: AiLevel[] = Object.keys(TEXTS.levels) as AiLevel[];
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  protected readonly freeSeats: Signal<SeatScreen[]> = computed(() => this.room().seats.filter((seat: SeatScreen) => seat.isFree));
  private readonly others: Signal<SeatScreen[]> = computed(() =>
    this.room().seats.filter((seat: SeatScreen) => !seat.isFree && !seat.isMe),
  );

  protected readonly title: Signal<string> = computed(() => {
    const { isSeated, isShared }: RoomScreen = this.room();
    const names: string[] = this.others().map(({ name }: SeatScreen) => name);

    return isSeated
      ? isShared
        ? TEXTS.setup.friends
        : TEXTS.setup.alone
      : names.length === 0
        ? TEXTS.setup.nobodyThere
        : fill(names.length === 1 ? TEXTS.setup.invitation : TEXTS.setup.invitationOfMany, { names: listed(names) });
  });
  protected readonly seats: Signal<SeatRow[]> = computed(() => {
    const { isShared, isPlaying, seats }: RoomScreen = this.room();

    return seats.map((seat: SeatScreen) => {
      const isOpen: boolean = seat.isFree && isShared && !isPlaying;

      return {
        ...seat,
        isOpen,
        title: isOpen ? TEXTS.setup.free : !seat.isMe ? seat.name : isShared ? fill(TEXTS.setup.me, { name: seat.name }) : TEXTS.table.you,
        hint: seat.isLeftByMe
          ? TEXTS.setup.yourSeat
          : seat.isFree && !isOpen
            ? TEXTS.common.ai
            : !seat.isPresent && !seat.isMe
              ? TEXTS.setup.away
              : '',
        removeLabel: fill(TEXTS.setup.remove, { name: seat.name }),
      };
    });
  });

  /** Whoever wants another seat sees which ones are free to take. */
  protected readonly isChangingSeat: WritableSignal<boolean> = signal(false);
  protected readonly canChangeSeat: Signal<boolean> = computed(
    () => this.room().isSeated && this.room().seats.some((seat: SeatScreen) => seat.canSit),
  );

  // Somebody chooses seat by seat, also where all AIs are the same at the moment.
  private readonly isChoosingEach: WritableSignal<boolean> = signal(false);
  /** How well all AIs play, or null if each has a level of its own. */
  protected readonly level: Signal<AiLevel | null> = computed(() =>
    this.isChoosingEach() ? null : levelOfAll(this.freeSeats().map(({ level }: SeatScreen) => level)),
  );

  /** As long as nobody else is there, friends have to be told first: one thing on the page is yellow. */
  protected readonly isInvitingFirst: Signal<boolean> = computed(() => this.room().canInvite && this.others().length === 0);
  protected readonly isAway: Signal<boolean> = computed(() => this.room().seats.some((seat: SeatScreen) => seat.isMe && !seat.isPresent));
  private readonly changes: Signal<string> = ruleNews(this.room);
  /** What somebody else has changed about the rules, for those who have to agree to them. */
  protected readonly news: Signal<string> = computed(() => (this.room().canSetUp && !this.isAway() ? this.changes() : ''));
  protected readonly status: Signal<string> = computed(() => {
    const { isSeated, isPlaying, isReady, canGetReady, waitingFor }: RoomScreen = this.room();

    return !isSeated
      ? isPlaying
        ? TEXTS.setup.joinRunning
        : TEXTS.setup.seatFirst
      : this.isAway()
        ? TEXTS.setup.givenUp
        : !canGetReady
          ? TEXTS.setup.fromNextRound
          : isReady && waitingFor.length > 0
            ? fill(TEXTS.setup.waitForOthers, { names: waitingFor.join(', ') })
            : isPlaying && !isReady
              ? TEXTS.setup.nextRound
              : '';
  });
  /** What happens with a touch on the button. */
  protected readonly readyText: Signal<string> = computed(() => {
    const { isReady, isShared, isPlaying }: RoomScreen = this.room();

    return isReady
      ? TEXTS.setup.notReady
      : !isShared
        ? TEXTS.setup.play
        : this.freeSeats().length > 0 && !isPlaying
          ? fill(TEXTS.setup.startWithAi, { count: this.freeSeats().length })
          : TEXTS.setup.ready;
  });

  protected toggleChangingSeat(): void {
    this.isChangingSeat.update((isChanging: boolean) => !isChanging);
  }

  protected async sit(seat: number): Promise<void> {
    const name: string | null = this.me.nameOrAsk();

    if (name !== null && (await this.api.sit(this.room().code, name, seat))) {
      this.isChangingSeat.set(false);
    }
  }

  protected async chooseLevelOfAll(event: Event): Promise<void> {
    const chosen: AiLevel | '' = chosenIn(event, this.level() ?? '') as AiLevel | '';
    this.isChoosingEach.set(chosen === '');

    if (chosen !== '') {
      await this.changeLevels(() => chosen);
    }
  }

  protected async chooseLevelOfOne(event: Event, { seat, level }: SeatScreen): Promise<void> {
    const chosen: AiLevel = chosenIn(event, level) as AiLevel;
    this.isChoosingEach.set(true);
    await this.changeLevels((other: SeatScreen) => (other.seat === seat ? chosen : other.level));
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

  private async changeLevels(levelOf: (seat: SeatScreen) => AiLevel): Promise<void> {
    const { code, seats }: RoomScreen = this.room();
    const levels: AiLevel[] = [...seats].sort((one: SeatScreen, other: SeatScreen) => one.seat - other.seat).map(levelOf);

    if (await this.api.changeLevels(code, levels)) {
      this.me.levels.set(levels);
    }
  }
}

/** `Anna`, `Anna und Beat`, `Anna, Beat und Carla`. */
function listed(names: string[]): string {
  return names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')}${TEXTS.common.and}${names.at(-1) ?? ''}`;
}
