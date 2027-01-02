import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  InputSignal,
  linkedSignal,
  output,
  OutputEmitterRef,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import { Title } from '@angular/platform-browser';
import { RoomApi } from '../api/room-api';
import { Bid, HandCard, Place, RoomScreen, SeatScreen, Speed, TableScreen, TrickCard } from '../api/types';
import { cardName } from '../cards/card-names';
import { Decks } from '../cards/decks';
import { PlayingCardComponent } from '../cards/playing-card.component';
import { Suits } from '../cards/suits';
import { ruleNews } from '../rules/rule-texts';
import { PLACE_CLASSES } from '../seats';
import { keepAwake } from '../shared/keep-awake';
import { passing, Passing } from '../shared/passing';
import { Sound, Sounds } from '../shared/sounds';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { AnnouncementComponent, AnnouncementText } from './announcement.component';
import { BID_PLACE, BidTextComponent } from './bid-text.component';
import { BiddingPanelComponent } from './bidding-panel.component';
import { ConfettiComponent } from './confetti.component';
import { ContractComponent } from './contract.component';
import { CountComponent } from './count.component';
import { CountdownComponent } from './countdown.component';
import { HandComponent } from './hand.component';
import { aidOf, Announcement, announcementOf, sentencesOf, soundsOf, visitsOf } from './news';
import { RoundResultComponent } from './round-result.component';
import { SeatComponent } from './seat.component';
import { TableMenuComponent } from './table-menu.component';
import { TrickComponent } from './trick.component';

/** A quick table does not wait for an announcement: it must be gone before the first card. */
const ANNOUNCED_FOR_MS: Record<Speed, number> = { Slow: 2200, Normal: 1500, Fast: 700 };
/** What others do beside the game is a sentence to read, and nobody has to act on it. */
const SENTENCE_FOR_MS: number = 2500;
/** Until the last piece has faded. */
const CONFETTI_FOR_MS: number = 2200;

/** The table during a game. It draws what the server decided; a touch sends back the number that came with it. */
@Component({
  selector: 'app-game-table',
  imports: [
    AnnouncementComponent,
    BiddingPanelComponent,
    BidTextComponent,
    ConfettiComponent,
    ContractComponent,
    CountComponent,
    CountdownComponent,
    HandComponent,
    PlayingCardComponent,
    RoundResultComponent,
    SeatComponent,
    TableMenuComponent,
    TrickComponent,
  ],
  templateUrl: './game-table.component.html',
  styleUrl: './game-table.component.scss',
})
export class GameTableComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly sounds: Sounds = inject(Sounds);
  private readonly suits: Suits = inject(Suits);
  private readonly announcement: Passing<AnnouncementText> = passing<AnnouncementText>();
  private readonly celebration: Passing<true> = passing<true>();
  private before: RoomScreen | null = null;

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly table: InputSignal<TableScreen> = input.required<TableScreen>();
  /** This person wants to give their seat back. */
  public readonly leave: OutputEmitterRef<void> = output();
  /** To the start page; the seat stays. */
  public readonly home: OutputEmitterRef<void> = output();
  public readonly toSetup: OutputEmitterRef<void> = output();
  /** This person has put the trick away. */
  public readonly cleared: OutputEmitterRef<void> = output();
  /** This person was given up, and is there again. */
  public readonly back: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  /** Something lies over the table: closing it with a touch must not play the card below. */
  protected readonly isCovered: WritableSignal<boolean> = signal(false);
  protected readonly announced: Signal<AnnouncementText | null> = this.announcement.current;
  /** This person has just won the game. */
  protected readonly isCelebrating: Signal<true | null> = this.celebration.current;
  /** What has just happened, for somebody who does not see the table. With another deck it would be in the wrong words, and goes. */
  protected readonly spoken: WritableSignal<string> = linkedSignal({ source: this.suits.names, computation: () => '' });
  protected readonly hasDoubling: Signal<boolean> = computed(() => this.room().rules.doubling !== 'None');
  protected readonly isDoubled: Signal<boolean> = computed(() => (this.table().contract?.doubled ?? 'None') !== 'None');
  protected readonly isBidding: Signal<boolean> = computed(() => !['PlayCard', 'None'].includes(this.table().question));
  protected readonly canPlay: Signal<boolean> = computed(() => this.table().isMyTurn && this.table().question === 'PlayCard');
  protected readonly names: Signal<Record<Place, string>> = computed(() => ({
    Me: TEXTS.table.you,
    Right: this.nameAt('Right'),
    Partner: this.nameAt('Partner'),
    Left: this.nameAt('Left'),
  }));
  /** The table has given this person up, or an AI already plays for them. */
  protected readonly isAway: Signal<boolean> = computed(() =>
    this.room().seats.some((seat: SeatScreen) => seat.isMe && (!seat.isPresent || seat.hasStandIn)),
  );

  /** Who has the highest bid, later who plays: a sentence that goes on with the bid. */
  protected readonly bidder: Signal<string> = computed(() => {
    const by: Place | undefined = this.table().contract?.by;
    const [yours, others] = this.isBidding() ? [TEXTS.table.youBid, TEXTS.table.bids] : [TEXTS.table.youPlay, TEXTS.table.plays];

    return by === undefined ? '' : by === 'Me' ? yours : fill(others, { name: this.names()[by] });
  });
  protected readonly bidderInResult: Signal<string> = computed(() => {
    const by: Place | undefined = this.table().contract?.by;

    return by === undefined ? '' : by === 'Me' ? TEXTS.result.you : this.names()[by];
  });
  protected readonly ruleNews: Signal<string> = ruleNews(this.room);
  /** The number of the highest bid among everything said: a pass from before it is no answer to it. */
  protected readonly highestCall: Signal<number> = computed(
    () => this.room().seats.find((seat: SeatScreen) => seat.place === this.table().contract?.by)?.lastCall?.number ?? 0,
  );

  // Every card has its turn: what was lifted falls back when the turn or the hand changes, not with every view.
  private readonly turn: Signal<string> = computed(() => `${String(this.canPlay())} ${this.table().hand.length}`);
  /** The card a finger has touched once. The second touch plays it. */
  protected readonly lifted: WritableSignal<string | null> = linkedSignal<string, string | null>({
    source: this.turn,
    computation: () => null,
  });

  // Whoever opens the last trick keeps it, also when the next one is put away meanwhile.
  private readonly openedTrick: WritableSignal<TrickCard[] | null> = signal<TrickCard[] | null>(null);
  protected readonly lastTrick: Signal<TrickCard[]> = computed(() => this.openedTrick() ?? this.table().lastTrick);

  /** The button that puts a full trick away, or null. Whoever has lifted the next card needs none: playing it clears the table. */
  protected readonly clearText: Signal<string | null> = computed(() => {
    const { trick, isTrickFull }: TableScreen = this.table();
    const winner: Place = trick.find((card: TrickCard) => card.isWinning)?.place ?? 'Me';

    return !isTrickFull || this.lifted() !== null
      ? null
      : winner === 'Me'
        ? TEXTS.table.clearYours
        : fill(TEXTS.table.clearOf, { name: this.names()[winner] });
  });
  /** What the table waits for, or what this person is asked. */
  protected readonly prompt: Signal<string> = computed(() => {
    const { question, isMyTurn, sidi, nothing, barrani, contract }: TableScreen = this.table();
    const name: string = this.nameAt(this.room().seats.find((seat: SeatScreen) => seat.isAsked)?.place);
    const lifted: string | null = this.lifted();

    switch (question) {
      case 'Speak':
        return isMyTurn
          ? TEXTS.table.yourCall
          : fill(sidi !== null && nothing !== null ? TEXTS.table.maySaySidi : TEXTS.table.thinks, { name });
      case 'SidiOrNothing':
        return isMyTurn ? fill(TEXTS.table.sidiFor, { bid: BID_PLACE }) : fill(TEXTS.table.sidiOfOther, { name });
      case 'BarraniOrNothing':
        return barrani === null
          ? fill(TEXTS.table.barraniOfOther, { name })
          : fill(TEXTS.table.barraniFor, { name: this.nameAt(contract?.doubledBy) });
      case 'PlayCard':
        return lifted !== null
          ? fill(TEXTS.table.tapAgain, { card: cardName(lifted, this.suits.names()) })
          : isMyTurn
            ? TEXTS.table.yourTurn
            : fill(TEXTS.table.waitingFor, { name });
      case 'None':
        return '';
    }
  });

  public constructor() {
    const title: Title = inject(Title);
    const decks: Decks = inject(Decks);

    keepAwake();
    effect(() => {
      const now: RoomScreen = this.room();
      this.tell(this.before, now);
      this.before = now;
    });
    // Whoever waits in another tab sees there that it is their turn.
    effect(() => {
      title.setTitle(this.table().isMyTurn ? TEXTS.table.turnTitle : TEXTS.common.appName);
    });
    effect(() => {
      void decks.fetchPictures(untracked(this.table).hand.map(({ card }: HandCard) => card));
    });
    inject(DestroyRef).onDestroy(() => {
      title.setTitle(TEXTS.common.appName);
    });
  }

  protected keepLastTrick(event: Event): void {
    this.openedTrick.set((event as ToggleEvent).newState === 'open' ? this.table().lastTrick : null);
  }

  protected cover(event: Event): void {
    this.isCovered.set((event as ToggleEvent).newState === 'open');
  }

  protected async answer(answer: number): Promise<void> {
    await this.api.answer(this.room().code, answer, this.table().moment);
  }

  /** Puts a lifted card back into the hand: whoever has changed their mind. Otherwise it puts a full trick away. */
  protected async touchTable(): Promise<void> {
    if (this.lifted() !== null) {
      this.lifted.set(null);
    } else {
      await this.clear();
    }
  }

  protected async clear(): Promise<void> {
    if (this.table().isTrickFull) {
      this.cleared.emit();
      await this.api.clearTable(this.room().code, this.table().moment);
    }
  }

  protected async goOn(): Promise<void> {
    await this.api.getReady(this.room().code, true, this.room().rules);
  }

  protected async standIn(seat: number): Promise<void> {
    await this.api.standIn(this.room().code, seat);
  }

  /** Makes heard and seen what has just happened. */
  private tell(before: RoomScreen | null, now: RoomScreen): void {
    if (before?.table === null || before?.table === undefined || now.table === null) {
      return;
    }

    const sounds: Sound[] = soundsOf(before, now);
    sounds.forEach((sound: Sound) => {
      this.sounds.play(sound);
    });

    if (sounds.includes('gameWon') && !matchMedia('(prefers-reduced-motion: reduce)').matches) {
      this.celebration.show(true, CONFETTI_FOR_MS);
    }

    const beside: string[] = [...visitsOf(before, now), ...aidOf(before, now)];
    const sentences: string[] = [...sentencesOf(before, now, this.suits.names()), ...beside];
    const news: Announcement | null = announcementOf(before.table, now.table);

    if (sentences.length > 0) {
      this.spoken.set(sentences.join(' '));
    }

    if (news !== null && now.table.contract !== null) {
      this.announcement.show(this.textOf(news, now.table.contract.bid), ANNOUNCED_FOR_MS[now.pace.speed]);
    } else if (beside.length > 0) {
      this.announcement.show({ who: beside.join('\n') }, SENTENCE_FOR_MS);
    }
  }

  private textOf({ by, call }: Announcement, bid: Bid): AnnouncementText {
    const name: string = this.nameAt(by);

    return call === null
      ? { who: by === 'Me' ? TEXTS.table.youPlay : fill(TEXTS.table.plays, { name }), bid }
      : { who: name, call: call === 'Sidi' ? TEXTS.calls.Sidi : TEXTS.calls.Barrani };
  }

  private nameAt(place: Place | null | undefined): string {
    const seat: SeatScreen | undefined = this.room().seats.find((other: SeatScreen) => other.place === place);

    return seat === undefined ? '' : seat.isMe ? TEXTS.table.you : seat.name;
  }
}
