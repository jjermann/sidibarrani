import { Component, computed, effect, inject, input, InputSignal, linkedSignal, Signal, signal, WritableSignal } from '@angular/core';
import { Router } from '@angular/router';
import { live, Live } from '../api/live';
import { RoomScreen, SeatScreen, TableScreen } from '../api/types';
import { GameTableComponent } from '../game/game-table.component';
import { HeldRoom, holdTrick } from '../game/hold-trick';
import { leavingTables } from '../leave-table';
import { ChosenRules, Me } from '../shared/me';
import { TEXTS } from '../texts/texts';
import { RoomSetupComponent } from './room-setup.component';

/** One table: its setup before a game, and the game while cards are dealt. */
@Component({
  selector: 'app-room-page',
  imports: [RoomSetupComponent, GameTableComponent],
  template: `
    @if (noWayIn(); as reason) {
      <main class="closed">
        <p>{{ reason }}</p>
        <button type="button" class="primary" (click)="goHome()">{{ texts.common.toStart }}</button>
      </main>
    } @else if (room(); as current) {
      @if (table(); as running) {
        <app-game-table
          [room]="current"
          [table]="running"
          (leave)="leave(current)"
          (home)="goHome()"
          (cleared)="held.release()"
          (back)="stream.reopen()"
          (toSetup)="isAtSetup.set(true)"
        />
      } @else {
        <app-room-setup [room]="current" (leave)="leave(current)" (home)="goHome()" (back)="stream.reopen()" />
      }
    } @else if (stream.value() === null && !isCutOff()) {
      <p class="soon" role="status">{{ texts.common.soon }}</p>
    }
    @if (isCutOff()) {
      <div class="cutOff" role="alert">{{ texts.table.reconnecting }}</div>
    }
  `,
  styles: `
    .closed {
      display: grid;
      place-content: center;
      gap: 20px;
      min-height: 100dvh;
      padding: 20px;
      text-align: center;
    }

    // Only if it takes a while: on a phone the tables in the page need some seconds to start, a server answers at once.
    .soon {
      display: grid;
      place-content: center;
      min-height: 100dvh;
      color: var(--on-felt-soft);
      animation: appear 0.2s 0.3s backwards;
    }

    .cutOff {
      position: fixed;
      z-index: 15;
      inset: auto 0 0;
      padding: 10px 16px calc(10px + env(safe-area-inset-bottom));
      background: var(--danger);
      text-align: center;
      font-weight: 600;
      // Most interruptions are over before anybody has to know of them.
      animation: appear 0.2s 0.4s backwards;
    }

    @keyframes appear {
      from {
        opacity: 0;
      }
    }
  `,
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
      : room !== null && !room.isSeated && !room.seats.some((seat: SeatScreen) => seat.canSit)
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

      // From the screen and not from what was touched: the server may have changed something else along with it.
      if (room?.canSetUp === true && room.rulesBy === null) {
        this.me.rules.update(({ rules }: ChosenRules) => ({ preset: room.preset, rules: room.preset === 'Custom' ? room.rules : rules }));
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
