import { Component, computed, inject, input, InputSignal, output, OutputEmitterRef, Signal, signal, WritableSignal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { AiLevel, RoomScreen, RulesChange, SeatScreen } from '../api/types';
import { Choice, ChoiceComponent, choicesOf } from '../choice.component';
import { NameFieldComponent } from '../name-field.component';
import { PageHeadComponent } from '../page-head.component';
import { RuleHelpComponent } from '../rule-help.component';
import { levelOfAll, PLACE_CLASSES } from '../seats';
import { Me } from '../shared/me';
import { SubPageComponent } from '../sub-page.component';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { InviteComponent } from './invite.component';
import { RuleEditorComponent } from './rule-editor.component';
import { ruleNews } from './rule-texts';

interface SeatRow extends SeatScreen {
  /** As long as friends may still come, a free seat is free, and not that of an AI. */
  readonly isOpen: boolean;
  /** To take now: for somebody without a seat, or who wants another one. */
  readonly isOffered: boolean;
  readonly title: string;
  readonly hint: string;
  readonly removeLabel: string;
}

/**
 * The table before a game with friends: who sits where, how well the AIs play, by which rules, and then it begins. For somebody who
 * followed a link it is the invitation. Alone nobody comes here: there the settings say how a game begins.
 */
@Component({
  selector: 'app-room-setup',
  imports: [
    ChoiceComponent,
    InviteComponent,
    NameFieldComponent,
    PageHeadComponent,
    RuleEditorComponent,
    RuleHelpComponent,
    SubPageComponent,
  ],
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
  protected readonly levelsOfOne: Choice[] = choicesOf(TEXTS.levels);
  protected readonly levels: Choice[] = [...this.levelsOfOne, { value: '', label: TEXTS.setup.levelsDiffer }];
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  protected readonly freeSeats: Signal<SeatScreen[]> = computed(() => this.room().seats.filter((seat: SeatScreen) => seat.isFree));
  private readonly others: Signal<SeatScreen[]> = computed(() =>
    this.room().seats.filter((seat: SeatScreen) => !seat.isFree && !seat.isMe),
  );

  protected readonly title: Signal<string> = computed(() => {
    const { isSeated }: RoomScreen = this.room();
    const names: string[] = this.others().map(({ name }: SeatScreen) => name);

    return isSeated
      ? TEXTS.setup.friends
      : names.length === 0
        ? TEXTS.setup.nobodyThere
        : fill(names.length === 1 ? TEXTS.setup.invitation : TEXTS.setup.invitationOfMany, { names: listed(names) });
  });
  protected readonly seats: Signal<SeatRow[]> = computed(() => {
    const { isPlaying, isSeated, seats }: RoomScreen = this.room();
    const isLooking: boolean = !isSeated || this.isChangingSeat();

    return seats.map((seat: SeatScreen) => {
      const isOpen: boolean = seat.isFree && !isPlaying;

      return {
        ...seat,
        isOpen,
        isOffered: seat.canSit && isLooking,
        title: isOpen ? TEXTS.setup.free : seat.isMe ? fill(TEXTS.setup.me, { name: seat.name }) : seat.name,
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
  /** Only with something to touch there is a bar at the bottom; otherwise it is said above the seats. */
  protected readonly hasBar: Signal<boolean> = computed(() => this.isAway() || this.room().canGetReady);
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
    const { isReady, isPlaying }: RoomScreen = this.room();

    return isReady
      ? TEXTS.setup.notReady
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

  protected async chooseLevelOfAll(chosen: string): Promise<void> {
    this.isChoosingEach.set(chosen === '');

    if (chosen !== '') {
      await this.changeLevels(() => chosen as AiLevel);
    }
  }

  protected async chooseLevelOfOne(chosen: string, { seat }: SeatScreen): Promise<void> {
    this.isChoosingEach.set(true);
    await this.changeLevels((other: SeatScreen) => (other.seat === seat ? (chosen as AiLevel) : other.level));
  }

  /** Somebody new does not see the table, but may be the only one who is left there. */
  protected async standIn(seat: number): Promise<void> {
    await this.api.standIn(this.room().code, seat);
  }

  protected async clear(seat: number): Promise<void> {
    await this.api.clearSeat(this.room().code, seat);
  }

  protected async changeRules({ after }: RulesChange): Promise<void> {
    await this.api.changeRules(this.room().code, after);
  }

  protected async toggleReady(): Promise<void> {
    const { code, isReady, rules }: RoomScreen = this.room();
    await this.api.getReady(code, !isReady, rules);
  }

  private async changeLevels(levelOf: (seat: SeatScreen) => AiLevel): Promise<void> {
    const { code, seats }: RoomScreen = this.room();
    const levels: AiLevel[] = [...seats].sort((one: SeatScreen, other: SeatScreen) => one.seat - other.seat).map(levelOf);

    await this.api.changeLevels(code, levels);
  }
}

/** `Anna`, `Anna und Beat`, `Anna, Beat und Carla`. */
function listed(names: string[]): string {
  return names.length < 2 ? names.join('') : `${names.slice(0, -1).join(', ')}${TEXTS.common.and}${names.at(-1) ?? ''}`;
}
