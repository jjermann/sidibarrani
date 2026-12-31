import { Component, computed, inject, input, InputSignal, linkedSignal, Signal, WritableSignal } from '@angular/core';
import { Router } from '@angular/router';
import { live, Live } from '../api/live';
import { RoomScreen, TableScreen } from '../api/types';
import { GameTableComponent } from '../game/game-table.component';
import { HeldRoom, holdTrick } from '../game/hold-trick';
import { TEXTS } from '../texts/texts';
import { RoomSetupComponent } from './room-setup.component';

/** One room: its setup before a game, the table while cards are dealt. */
@Component({
  selector: 'app-room-page',
  imports: [RoomSetupComponent, GameTableComponent],
  template: `
    @if (stream.isGone()) {
      <main class="gone">
        <p>{{ texts.refusals.RoomNotFound }}</p>
        <button type="button" class="primary" (click)="goHome()">{{ texts.common.back }}</button>
      </main>
    } @else if (room(); as current) {
      @if (table(); as running) {
        <app-game-table [room]="current" [table]="running" (left)="goHome()" (cleared)="held.release()" (toSetup)="isAtSetup.set(true)" />
      } @else {
        <app-room-setup [room]="current" (left)="goHome()" />
      }
    }
    @if (room() !== null && !stream.isConnected()) {
      <div class="offline" role="alert">{{ texts.table.reconnecting }}</div>
    }
  `,
  styles: `
    .gone {
      display: grid;
      place-content: center;
      gap: 20px;
      min-height: 100dvh;
      padding: 20px;
      text-align: center;
    }

    .offline {
      position: fixed;
      z-index: 15;
      inset: auto 0 0;
      padding: 10px 16px calc(10px + env(safe-area-inset-bottom));
      background: var(--danger);
      text-align: center;
      font-weight: 600;
    }
  `,
})
export class RoomPage {
  private readonly router: Router = inject(Router);

  public readonly code: InputSignal<string> = input.required<string>();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly stream: Live<RoomScreen> = live<RoomScreen>(() => `/api/rooms/${this.code()}/stream`);
  protected readonly held: HeldRoom = holdTrick(this.stream.value);
  protected readonly room: Signal<RoomScreen | null> = this.held.shown;
  private readonly isGameOver: Signal<boolean> = computed(() => (this.room()?.table?.result?.hasWon ?? null) !== null);
  /** After a game its result stays until this person wants other rules or seats; the next game leads back to the table. */
  protected readonly isAtSetup: WritableSignal<boolean> = linkedSignal<boolean, boolean>({
    source: this.isGameOver,
    computation: () => false,
  });
  protected readonly table: Signal<TableScreen | null> = computed(() => (this.isAtSetup() ? null : (this.room()?.table ?? null)));

  protected goHome(): void {
    void this.router.navigate(['/']);
  }
}
