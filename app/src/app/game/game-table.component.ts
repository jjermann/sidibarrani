import {
  Component,
  computed,
  effect,
  inject,
  input,
  InputSignal,
  output,
  OutputEmitterRef,
  Signal,
  signal,
  WritableSignal,
} from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Place, RoomScreen, SeatScreen, TableScreen, TrickCard } from '../api/types';
import { PlayingCardComponent } from '../cards/playing-card.component';
import { PLACE_CLASSES, seatName } from '../seats';
import { keepAwake } from '../shared/keep-awake';
import { passing, Passing } from '../shared/passing';
import { Sounds } from '../shared/sounds';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { AnnouncementComponent, AnnouncementText } from './announcement.component';
import { BID_PLACE, BidTextComponent } from './bid-text.component';
import { BiddingPanelComponent } from './bidding-panel.component';
import { ContractComponent } from './contract.component';
import { CountdownComponent } from './countdown.component';
import { HandComponent } from './hand.component';
import { Announcement, announcementOf, soundsOf } from './news';
import { RoundResultComponent } from './round-result.component';
import { SeatComponent } from './seat.component';
import { TableMenuComponent } from './table-menu.component';
import { TrickComponent } from './trick.component';

const ANNOUNCED_FOR_MS: number = 1500;

/** The table during a game. It draws what the server decided; a touch sends back the number that came with it. */
@Component({
  selector: 'app-game-table',
  imports: [
    AnnouncementComponent,
    BiddingPanelComponent,
    BidTextComponent,
    ContractComponent,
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
  private readonly announcement: Passing<AnnouncementText> = passing<AnnouncementText>(ANNOUNCED_FOR_MS);
  private before: RoomScreen | null = null;

  public readonly room: InputSignal<RoomScreen> = input.required<RoomScreen>();
  public readonly table: InputSignal<TableScreen> = input.required<TableScreen>();
  public readonly left: OutputEmitterRef<void> = output();
  public readonly toSetup: OutputEmitterRef<void> = output();
  /** This person has put the trick away. */
  public readonly cleared: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly places: typeof PLACE_CLASSES = PLACE_CLASSES;
  /** Something lies over the table: closing it with a touch must not play the card below. */
  protected readonly isCovered: WritableSignal<boolean> = signal(false);
  protected readonly announced: Signal<AnnouncementText | null> = this.announcement.current;
  protected readonly target: Signal<string> = computed(() => fill(TEXTS.table.target, { target: this.table().target }));
  protected readonly hasDoubling: Signal<boolean> = computed(() => this.room().rules.doubling !== 'None');
  protected readonly isBidding: Signal<boolean> = computed(() => !['PlayCard', 'None'].includes(this.table().question));
  protected readonly canPlay: Signal<boolean> = computed(() => this.table().isMyTurn && this.table().question === 'PlayCard');
  protected readonly bidder: Signal<string> = computed(() => this.nameAt(this.table().contract?.by));
  protected readonly bidderInResult: Signal<string> = computed(() =>
    this.table().contract?.by === 'Me' ? TEXTS.result.you : this.bidder(),
  );

  /** The button that puts a full trick away, or null. */
  protected readonly clearText: Signal<string | null> = computed(() => {
    const { trick, isTrickFull }: TableScreen = this.table();
    const winner: Place | undefined = trick.find((card: TrickCard) => card.isWinning)?.place;

    return !isTrickFull ? null : winner === 'Me' ? TEXTS.table.clearYours : fill(TEXTS.table.clearOf, { name: this.nameAt(winner) });
  });
  /** What the table waits for, or what this person is asked. */
  protected readonly prompt: Signal<string> = computed(() => {
    const { question, isMyTurn, sidi, nothing, barrani, contract }: TableScreen = this.table();
    const name: string = this.nameAt(this.room().seats.find((seat: SeatScreen) => seat.isAsked)?.place);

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
        return isMyTurn ? TEXTS.table.yourTurn : fill(TEXTS.table.waitingFor, { name });
      case 'None':
        return '';
    }
  });

  public constructor() {
    keepAwake();
    effect(() => {
      const now: RoomScreen = this.room();
      this.tell(this.before, now);
      this.before = now;
    });
  }

  protected cover(event: Event): void {
    this.isCovered.set((event as ToggleEvent).newState === 'open');
  }

  protected async answer(answer: number): Promise<void> {
    await this.api.answer(this.room().code, answer, this.table().moment);
  }

  protected async clear(): Promise<void> {
    if (this.table().isTrickFull) {
      this.cleared.emit();
      await this.api.clearTable(this.room().code, this.table().moment);
    }
  }

  protected async goOn(): Promise<void> {
    await this.api.getReady(this.room().code, true);
  }

  protected async standIn(seat: number): Promise<void> {
    await this.api.standIn(this.room().code, seat);
  }

  protected async leave(): Promise<void> {
    if (confirm(TEXTS.table.leaveQuestion)) {
      await this.goHome();
    }
  }

  protected async goHome(): Promise<void> {
    if (await this.api.leave(this.room().code)) {
      this.left.emit();
    }
  }

  /** Makes heard and seen what has just happened. */
  private tell(before: RoomScreen | null, now: RoomScreen): void {
    if (before?.table === null || before?.table === undefined || now.table === null) {
      return;
    }

    soundsOf(before, now).forEach((sound) => {
      this.sounds.play(sound);
    });

    const news: Announcement | null = announcementOf(before.table, now.table);

    if (news !== null && now.table.contract !== null) {
      this.announcement.show(this.textOf(news, now.table.contract.bid));
    }
  }

  private textOf({ by, call }: Announcement, bid: AnnouncementText['bid']): AnnouncementText {
    const name: string = this.nameAt(by);

    return call === null
      ? { who: by === 'Me' ? TEXTS.table.youPlay : fill(TEXTS.table.plays, { name }), call: null, bid }
      : { who: name, call: call === 'Sidi' ? TEXTS.calls.Sidi : TEXTS.calls.Barrani, bid };
  }

  private nameAt(place: Place | null | undefined): string {
    const seat: SeatScreen | undefined = this.room().seats.find((other: SeatScreen) => other.place === place);

    return seat === undefined ? '' : seat.isMe ? TEXTS.table.you : seatName(seat);
  }
}
