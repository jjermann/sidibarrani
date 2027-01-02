import { Component, computed, effect, inject, input, InputSignal, linkedSignal, Signal, signal, WritableSignal } from '@angular/core';
import { Router } from '@angular/router';
import { live, Live } from '../api/live';
import { RoomScreen, SeatScreen, TableScreen } from '../api/types';
import { GameTableComponent } from '../game/game-table.component';
import { HeldRoom, holdTrick } from '../game/hold-trick';
import { leavingTables } from '../leave-table';
import { NoticeComponent } from '../notice.component';
import { PageHeadComponent } from '../page-head.component';
import { Me } from '../shared/me';
import { TEXTS } from '../texts/texts';
import { RoomSetupComponent } from './room-setup.component';

/** One table: its setup before a game, and the game while cards are dealt. */
@Component({
  selector: 'app-room-page',
  imports: [GameTableComponent, NoticeComponent, PageHeadComponent, RoomSetupComponent],
  templateUrl: './room.page.html',
  styleUrl: './room.page.scss',
})
export class RoomPage {
  private readonly router: Router = inject(Router);
  private readonly me: Me = inject(Me);
  private readonly leaveTable: (table: RoomScreen) => Promise<boolean> = leavingTables();

  public readonly code: InputSignal<string> = input.required<string>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly stream: Live<RoomScreen> = live<RoomScreen>(() => `/api/rooms/${this.code()}/stream`);
  protected readonly held: HeldRoom = holdTrick(this.stream.value);
  /** Whoever leaves does not need to see the table without them. */
  private readonly isLeaving: WritableSignal<boolean> = signal(false);
  protected readonly room: Signal<RoomScreen | null> = computed(() => (this.isLeaving() ? null : this.held.shown()));
  /** Why somebody cannot come to this table, in words, or null. */
  protected readonly noWayIn: Signal<string | null> = computed(() => {
    const room: RoomScreen | null = this.room();

    return this.stream.isGone()
      ? TEXTS.refusals.RoomNotFound
      : room !== null && !room.isSeated && !room.seats.some((seat: SeatScreen) => seat.isFree)
        ? TEXTS.setup.allSeatsTaken
        : null;
  });
  /** With a table on the page every doubt about the line counts, without one only a failure: it is just being opened. */
  protected readonly isCutOff: Signal<boolean> = computed(
    () => !this.stream.isGone() && (this.room() === null ? this.stream.isConnected() === false : this.stream.isConnected() !== true),
  );
  private readonly isGameOver: Signal<boolean> = computed(() => (this.room()?.table?.result?.hasWon ?? null) !== null);
  /** After a game its result stays until this person wants other rules or seats; the next game leads back to the table. */
  protected readonly isAtSetup: WritableSignal<boolean> = linkedSignal<boolean, boolean>({
    source: this.isGameOver,
    computation: () => false,
  });
  protected readonly table: Signal<TableScreen | null> = computed(() => (this.isAtSetup() ? null : (this.room()?.table ?? null)));

  public constructor() {
    effect(() => {
      const room: RoomScreen | null = this.room();

      if (room?.isSeated === true) {
        this.me.tableOf(room.isShared).set(room.code);
      }
    });
  }

  /**
   * Gives the seat back. It is done here and not by what lies on the page: the next screen may come before the answer, and then that is no
   * longer there.
   */
  protected async leave(table: RoomScreen): Promise<void> {
    this.isLeaving.set(true);

    if (await this.leaveTable(table)) {
      this.goHome();
    } else {
      this.isLeaving.set(false);
    }
  }

  protected goHome(): void {
    void this.router.navigate(['/']);
  }
}
