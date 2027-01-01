import { Component, computed, effect, inject, Signal, signal, untracked, WritableSignal } from '@angular/core';
import { Router } from '@angular/router';
import { Line, News } from '../api/line';
import { live, Live } from '../api/live';
import { Reply, RoomApi } from '../api/room-api';
import { AiLevel, OpenRoomRequest, RoomScreen, RoomSummary, SeatScreen, UsAndThem } from '../api/types';
import { DeckSheetComponent } from '../cards/deck-sheet.component';
import { leavingTables } from '../leave-table';
import { NameFieldComponent } from '../name-field.component';
import { OwnSettingsComponent } from '../own-settings.component';
import { RuleHelpComponent } from '../rule-help.component';
import { levelOfAll } from '../seats';
import { ChosenRules, Me } from '../shared/me';
import { Notices } from '../shared/notices';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { AboutComponent } from './about.component';
import { CodeFieldComponent } from './code-field.component';
import { NewGameSettingsComponent } from './new-game-settings.component';

interface TableRow {
  readonly code: string;
  readonly names: string;
  readonly state: string;
}

/** The two ways into a game, alone and with friends: each goes on where this person has left off, or begins. */
@Component({
  selector: 'app-start-page',
  imports: [
    AboutComponent,
    CodeFieldComponent,
    DeckSheetComponent,
    NameFieldComponent,
    NewGameSettingsComponent,
    OwnSettingsComponent,
    RuleHelpComponent,
  ],
  templateUrl: './start.page.html',
  styleUrl: './start.page.scss',
})
export class StartPage {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly router: Router = inject(Router);
  private readonly notices: Notices = inject(Notices);
  private readonly line: Line = inject(Line);
  private readonly leave: (table: RoomScreen) => Promise<boolean> = leavingTables();
  protected readonly me: Me = inject(Me);

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly news: Signal<News | null> = this.line.news;
  /** Where nobody else can come, there is nothing to offer and nothing to look for. */
  protected readonly canShare: boolean = this.line.canShare;
  private readonly tables: Live<RoomSummary[]> = live<RoomSummary[]>(() => (this.canShare ? '/api/rooms/stream' : null));
  protected readonly isBusy: WritableSignal<boolean> = signal(false);
  /** The tables in the page may have to start first, and whoever has touched it has to see that something happens. */
  protected readonly isOpeningAlone: WritableSignal<boolean> = signal(false);
  protected readonly isAskingForName: WritableSignal<boolean> = signal(false);
  /** Only then the server is asked which rules there are, and every time anew: it may have been out of reach. */
  protected readonly areSettingsOpen: WritableSignal<boolean> = signal(false);
  protected readonly isCutOff: Signal<boolean> = computed(() => this.tables.isConnected() === false);

  // What the server has said last about each remembered table.
  private readonly known: WritableSignal<RoomScreen[]> = signal<RoomScreen[]>([]);
  /** The remembered tables as they are; null as long as the server was not asked, or if there is none. */
  protected readonly alone: Signal<RoomScreen | null> = computed(() => this.tableAt(this.me.alone()));
  protected readonly friends: Signal<RoomScreen | null> = computed(() => this.tableAt(this.me.friends()));

  /** What is most likely wanted: one thing on the page is yellow. Where friends may be waiting comes first. */
  protected readonly main: Signal<'alone' | 'friends' | 'name'> = computed(() =>
    this.isAskingForName() ? 'name' : this.me.friends() !== '' && !this.isCutOff() ? 'friends' : 'alone',
  );
  protected readonly aloneHint: Signal<string> = computed(() => {
    const score: UsAndThem | undefined = this.alone()?.table?.score;

    return this.isOpeningAlone()
      ? TEXTS.common.soon
      : this.me.alone() === ''
        ? this.choice()
        : score === undefined
          ? ''
          : fill(TEXTS.start.score, score);
  });
  protected readonly friendsHint: Signal<string> = computed(() => {
    const table: RoomScreen | null = this.friends();
    const others: string[] = (table?.seats ?? []).filter((seat: SeatScreen) => !seat.isFree && !seat.isMe).map(({ name }) => name);

    return !this.canShare
      ? TEXTS.start.noFriends
      : this.isCutOff()
        ? TEXTS.start.noConnection
        : this.me.friends() === ''
          ? TEXTS.start.friendsHint
          : table === null
            ? ''
            : others.join(', ') || TEXTS.start.nobodyElse;
  });
  protected readonly openTables: Signal<TableRow[]> = computed(() =>
    (this.isCutOff() ? [] : (this.tables.value() ?? []))
      .filter((table: RoomSummary) => table.code !== this.me.friends())
      .map(({ code, names, freeSeats, isPlaying }: RoomSummary) => ({
        code,
        names: names.join(', '),
        state: fill(isPlaying ? TEXTS.start.playing : TEXTS.start.freeSeats, { count: freeSeats }),
      })),
  );

  /** How a new game alone begins: `Hausregeln, KI stark`. */
  private readonly choice: Signal<string> = computed(() => {
    // The first seat is the own one.
    const level: AiLevel | null = levelOfAll(this.me.levels().slice(1));
    const rules: string = TEXTS.start.rules[this.me.rules().preset];

    return fill(level === null ? TEXTS.start.choiceMixed : TEXTS.start.choice[level], { rules });
  });

  public constructor() {
    // Whenever the server says something, and after a while it repeats itself: meanwhile friends may have come or begun to play. To listen
    // to the table itself would mean to be there. Alone nothing changes meanwhile, so once is enough.
    effect(() => {
      if (this.tables.value() !== null || !this.canShare) {
        untracked(() => {
          void this.look(this.me.alone);
          void this.look(this.me.friends);
        });
      }
    });
  }

  protected async playAlone(): Promise<void> {
    await (this.me.alone() === '' ? this.open({ isShared: false, isReady: true }) : this.goTo(this.me.alone()));
  }

  protected async playWithFriends(): Promise<void> {
    if (this.isCutOff()) {
      this.tables.reopen();
    } else if (this.me.friends() !== '') {
      await this.goTo(this.me.friends());
    } else if (this.me.nameOrAsk() === null) {
      this.isAskingForName.set(true);
    } else {
      await this.open({ isShared: true, isReady: false });
    }
  }

  /** With the name that was missing. */
  protected async openTable(event: Event): Promise<void> {
    event.preventDefault();
    await this.playWithFriends();
  }

  /** Gives up the remembered table, if the own seat is still there, and opens another one of its kind: alone that deals at once. */
  protected async startAnew(isShared: boolean): Promise<void> {
    const remembered: WritableSignal<string> = this.me.tableOf(isShared);
    await this.look(remembered);
    const table: RoomScreen | null = this.tableAt(remembered());

    if (table === null || (await this.leave(table))) {
      await this.open({ isShared, isReady: !isShared });
    }
  }

  protected async goTo(code: string): Promise<void> {
    await this.router.navigate(['/tisch', code]);
  }

  /** Opens a table with what this person has among the settings. */
  private async open(table: Pick<OpenRoomRequest, 'isShared' | 'isReady'>): Promise<void> {
    const { preset, rules }: ChosenRules = this.me.rules();
    const isOwn: boolean = preset === 'Custom';
    const wish: OpenRoomRequest = {
      ...table,
      preset,
      rules: isOwn ? rules : null,
      name: this.me.name(),
      levels: this.me.levels(),
      pace: this.me.pace(),
    };
    this.isBusy.set(true);
    this.isOpeningAlone.set(!table.isShared);
    const { value, isRefused }: Reply<string> = await this.api.openRoom(wish);
    const code: string | null = isOwn && isRefused ? await this.openByHouseRules(wish) : value;
    this.isBusy.set(false);
    this.isOpeningAlone.set(false);

    if (code !== null) {
      await this.goTo(code);
    }
  }

  /** Own rules that this browser has kept for long may no longer be possible. If it was them, they go, and do not stand in the way again. */
  private async openByHouseRules(wish: OpenRoomRequest): Promise<string | null> {
    const house: ChosenRules = { preset: 'House', rules: null };
    const { value }: Reply<string> = await this.api.openRoom({ ...wish, ...house });

    if (value !== null) {
      this.me.rules.set(house);
      this.notices.show(TEXTS.start.ownRulesRefused);
    }

    return value;
  }

  /** Asks what has become of a remembered table. Where no seat waits any more, or no game alone goes on, it is forgotten. */
  private async look(remembered: WritableSignal<string>): Promise<void> {
    if (remembered() === '') {
      return;
    }

    try {
      const table: RoomScreen | null = await this.api.find(remembered());

      if (table?.isSeated === true && (table.isShared || table.isPlaying)) {
        this.known.update((tables: RoomScreen[]) => [table, ...tables.filter((other: RoomScreen) => other.code !== table.code)]);
      } else {
        remembered.set('');
      }
    } catch {
      // Nobody could be asked: what the browser remembers still counts, until the line is back.
    }
  }

  private tableAt(code: string): RoomScreen | null {
    return this.known().find((table: RoomScreen) => table.code === code) ?? null;
  }
}
