import {
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  InputSignal,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import { Router } from '@angular/router';
import { Line, News } from '../api/line';
import { live, Live } from '../api/live';
import { Obstacle, OtherHalf, Wish } from '../api/other-half';
import { Reply, RoomApi } from '../api/room-api';
import { AiLevel, OpenRoomRequest, RoomScreen, RoomSummary, SeatScreen, UsAndThem } from '../api/types';
import { leavingTables } from '../leave-table';
import { NameFieldComponent } from '../name-field.component';
import { PageHeadComponent } from '../page-head.component';
import { RuleHelpComponent } from '../rules/rule-help.component';
import { levelOfAll } from '../seats';
import { ChosenRules, Me, USUAL } from '../shared/me';
import { Notices } from '../shared/notices';
import { SubPageComponent } from '../sub-page.component';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { AboutComponent } from './about.component';
import { CodeFieldComponent } from './code-field.component';

type Way = 'alone' | 'friends';

interface TableRow {
  readonly code: string;
  readonly names: string;
  readonly state: string;
}

/**
 * The two ways into a game, alone and with friends: each goes on where this person has left off, or begins. Both halves of the app have this
 * page. Each plays its own way, looks after the table of that one only, and leads to the other half for the other one.
 */
@Component({
  selector: 'app-start-page',
  imports: [AboutComponent, CodeFieldComponent, NameFieldComponent, PageHeadComponent, RuleHelpComponent, SubPageComponent],
  templateUrl: './start.page.html',
  styleUrl: './start.page.scss',
})
export class StartPage {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly router: Router = inject(Router);
  private readonly notices: Notices = inject(Notices);
  private readonly line: Line = inject(Line);
  private readonly otherHalf: OtherHalf = this.line.otherHalf();
  private readonly leave: (table: RoomScreen) => Promise<boolean> = leavingTables();
  private readonly host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly destroyRef: DestroyRef = inject(DestroyRef);
  protected readonly me: Me = inject(Me);

  // What somebody wants who comes from the other half with a tap: undefined, unless the address ends with it.
  public readonly play: InputSignal<string | undefined> = input<string>();
  public readonly code: InputSignal<string | undefined> = input<string>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly news: Signal<News | null> = this.line.news;
  /** Whether this is the online half. */
  protected readonly isShared: boolean = this.line.isShared;
  private readonly here: Way = this.isShared ? 'friends' : 'alone';
  private readonly there: Way = this.isShared ? 'alone' : 'friends';
  private readonly tables: Live<RoomSummary[]> = live<RoomSummary[]>(() => (this.isShared ? '/api/rooms/stream' : null));
  /** The way somebody has just taken. The tables in the page or the other half may have to start first, and one has to see that it goes on. */
  protected readonly taken: WritableSignal<Way | null> = signal<Way | null>(null);
  protected readonly isBusy: Signal<boolean> = computed(() => this.taken() !== null);
  /** What is in the way, as far as one knows. In this half it can only be the line to its server. */
  protected readonly obstacles: Signal<Record<Way, Obstacle | ''>> = computed(() => {
    const here: Obstacle | '' = this.tables.isConnected() === false ? 'NoConnection' : '';
    const there: Obstacle | '' = this.otherHalf.obstacle();

    return this.isShared ? { alone: there, friends: here } : { alone: here, friends: there };
  });

  // The code of the remembered table that is in this half, and what was said last about it. The other one is the business of the other half.
  private readonly remembered: WritableSignal<string> = this.me.tableOf(this.isShared);
  private readonly known: WritableSignal<RoomScreen | null> = signal<RoomScreen | null>(null);
  /** The remembered table as it is; null as long as nobody was asked, and if there is none. */
  protected readonly table: Signal<RoomScreen | null> = computed(() => {
    const table: RoomScreen | null = this.known();

    return table?.code === this.remembered() ? table : null;
  });

  /** What is most likely wanted: one thing on the page is yellow, if it can be had. Where friends may be waiting comes first. */
  protected readonly main: Signal<Way | null> = computed(() => {
    const { alone, friends }: Record<Way, Obstacle | ''> = this.obstacles();

    return this.isShared && this.me.friends() !== '' && friends === '' ? 'friends' : alone === '' ? 'alone' : null;
  });
  /** What stands below each of the two. */
  protected readonly hints: Signal<Record<Way, string>> = computed(() => ({
    alone: this.hintOf('alone', this.aloneHint()),
    friends: this.hintOf('friends', this.friendsHint()),
  }));
  private readonly aloneHint: Signal<string> = computed(() => {
    const score: UsAndThem | undefined = this.table()?.table?.score;

    return this.me.alone() === '' ? this.choice() : this.isShared || score === undefined ? '' : fill(TEXTS.start.score, score);
  });
  private readonly friendsHint: Signal<string> = computed(() => {
    const table: RoomScreen | null = this.isShared ? this.table() : null;
    const others: string[] = (table?.seats ?? []).filter((seat: SeatScreen) => !seat.isFree && !seat.isMe).map(({ name }) => name);

    return this.me.friends() === '' ? TEXTS.start.friendsHint : table === null ? '' : others.join(', ') || TEXTS.start.nobodyElse;
  });
  protected readonly openTables: Signal<TableRow[]> = computed(() =>
    (this.obstacles().friends === '' ? (this.tables.value() ?? []) : [])
      .filter((table: RoomSummary) => table.code !== this.me.friends())
      .map(({ code, names, freeSeats, isPlaying }: RoomSummary) => ({
        code,
        names: names.join(', '),
        state: isPlaying ? TEXTS.common.running : fill(TEXTS.start.freeSeats, { count: freeSeats }),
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
      if (this.tables.value() !== null || !this.isShared) {
        untracked(() => void this.look());
      }
    });
    effect(() => {
      if (this.play() !== undefined) {
        untracked(() => void this.playAtOnce());
      } else if (this.code() !== undefined) {
        untracked(() => void this.forgetTap());
      }
    });
  }

  protected async playAlone(): Promise<void> {
    if (this.isShared) {
      await this.goOver('play');
    } else if (this.me.alone() !== '') {
      await this.goTo(this.me.alone());
    } else {
      await this.open();
    }
  }

  protected async playWithFriends(): Promise<void> {
    if (!this.isShared) {
      await this.goOver('play');
    } else if (this.obstacles().friends !== '') {
      this.tables.reopen();
    } else if (this.me.friends() !== '') {
      await this.goTo(this.me.friends());
    } else if (this.me.nameOrAsk() === null) {
      this.host.querySelector<HTMLElement>('form')?.showPopover();
    } else {
      await this.open();
    }
  }

  /** With the name that was missing. Also while the line is broken: then it is said that nobody answers. */
  protected async openTable(event: Event): Promise<void> {
    event.preventDefault();

    if (this.me.nameOrAsk() !== null) {
      await this.open();
    }
  }

  /** Gives up the remembered table, if the own seat is still there, and opens another one. */
  protected async startAnew(): Promise<void> {
    await this.look();
    const table: RoomScreen | null = this.table();

    if (table === null || (await this.leave(table))) {
      await this.open();
    }
  }

  protected async goTo(code: string): Promise<void> {
    // Until the table was there, somebody may have gone elsewhere: then that counts.
    if (!this.destroyRef.destroyed) {
      await this.forgetTap();
      await this.router.navigate(['/tisch', code]);
    }
  }

  /** To the other half, where the wish comes true at once. */
  protected async goOver(wish: Wish): Promise<void> {
    this.taken.set(this.there);
    await this.otherHalf.go(wish);
    this.taken.set(null);
  }

  protected openSettings(): void {
    void this.router.navigate(['/einstellungen']);
  }

  /**
   * The one tap in the other half has to be enough. Only if the table that was to go on is gone, nothing else begins unasked, and one is told.
   * A game alone that has come to its end makes room for the next one, and where friends have given the own seat away one can sit down again.
   */
  private async playAtOnce(): Promise<void> {
    const wanted: string = this.remembered();
    this.taken.set(this.here);
    const table: RoomScreen | null = await this.look();
    this.taken.set(null);
    const isForgotten: boolean = this.remembered() !== wanted;

    if (isForgotten && table === null) {
      this.notices.show(TEXTS.refusals.RoomNotFound);
    } else if (isForgotten && this.isShared) {
      await this.goTo(wanted);
    } else {
      await (this.isShared ? this.playWithFriends() : this.playAlone());
    }

    await this.forgetTap();
  }

  /** Takes the tap out of the address: coming back to this page or loading it anew must not repeat it. */
  private async forgetTap(): Promise<void> {
    if (!this.destroyRef.destroyed && (this.play() !== undefined || this.code() !== undefined)) {
      await this.router.navigate(['/'], { replaceUrl: true });
    }
  }

  private hintOf(way: Way, otherwise: string): string {
    const obstacle: Obstacle | '' = this.obstacles()[way];

    return this.taken() === way ? TEXTS.common.soon : obstacle === '' ? otherwise : TEXTS.start.obstacles[obstacle];
  }

  /** Opens a table with what this person has among the settings. Alone that deals at once. */
  private async open(): Promise<void> {
    const { preset, rules }: ChosenRules = this.me.rules();
    const wish: OpenRoomRequest = {
      isShared: this.isShared,
      isReady: !this.isShared,
      preset,
      rules: preset === 'Custom' ? rules : null,
      name: this.me.name(),
      levels: this.me.levels(),
      pace: this.me.pace(),
    };
    this.taken.set(this.here);
    const { value, isRefused }: Reply<string> = await this.api.openRoom(wish);
    const code: string | null = isRefused ? await this.openWithTheUsual(wish) : value;
    this.taken.set(null);

    if (code !== null) {
      await this.goTo(code);
    }
  }

  /** What this browser has kept for long may no longer be possible. If it was that, it goes, and does not stand in the way again. */
  private async openWithTheUsual(wish: OpenRoomRequest): Promise<string | null> {
    const { value }: Reply<string> = await this.api.openRoom({ ...wish, ...USUAL });

    if (value !== null) {
      this.me.choose(USUAL);
      this.notices.show(TEXTS.start.choiceRefused);
    }

    return value;
  }

  /**
   * Asks what has become of the remembered table, and gives it back if there still is one. Where no seat waits any more, or no game alone goes
   * on, it is forgotten.
   */
  private async look(): Promise<RoomScreen | null> {
    if (this.remembered() === '') {
      return null;
    }

    try {
      const table: RoomScreen | null = await this.api.find(this.remembered());

      if (table?.isSeated === true && (table.isShared || table.isPlaying)) {
        this.known.set(table);
      } else {
        this.remembered.set('');
      }

      return table;
    } catch {
      // Nobody could be asked: what the browser remembers still counts, until the line is back.
      return null;
    }
  }
}
