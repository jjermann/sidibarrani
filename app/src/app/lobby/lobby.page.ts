import { Component, computed, inject, Signal, signal, WritableSignal } from '@angular/core';
import { Router } from '@angular/router';
import { live, Live } from '../api/live';
import { RoomApi } from '../api/room-api';
import { Pace, RoomSummary } from '../api/types';
import { Me } from '../shared/me';
import { Notices } from '../shared/notices';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';

interface RoomRow {
  readonly code: string;
  readonly names: string;
  readonly state: string;
}

@Component({
  selector: 'app-lobby-page',
  templateUrl: './lobby.page.html',
  styleUrl: './lobby.page.scss',
})
export class LobbyPage {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly notices: Notices = inject(Notices);
  private readonly router: Router = inject(Router);
  private readonly rooms: Live<RoomSummary[]> = live<RoomSummary[]>(() => '/api/rooms/stream');

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly me: Me = inject(Me);
  protected readonly isBusy: WritableSignal<boolean> = signal(false);
  protected readonly openRooms: Signal<RoomRow[]> = computed(() =>
    (this.rooms.value() ?? []).map((room: RoomSummary) => ({
      code: room.code,
      names: room.names.join(', '),
      state: room.isPlaying ? TEXTS.lobby.playing : fill(TEXTS.lobby.freeSeats, { count: room.freeSeats }),
    })),
  );

  protected rename(event: Event): void {
    this.me.name.set((event.target as HTMLInputElement).value);
  }

  /** You and three AIs, straight into the game. */
  protected async playAlone(): Promise<void> {
    await this.withName(async (name: string) => {
      const code: string | null = await this.api.playAlone(name);

      if (code !== null) {
        await this.arrive(code);
      }
    });
  }

  protected async openRoom(): Promise<void> {
    await this.withName(async (name: string) => {
      const code: string | null = await this.api.openRoom(true);

      if (code !== null && (await this.api.sit(code, name, 0))) {
        await this.arrive(code);
      }
    });
  }

  protected async goTo(code: string): Promise<void> {
    await this.router.navigate(['/tisch', code]);
  }

  /** To the own new table, which plays at the pace this person is used to. */
  private async arrive(code: string): Promise<void> {
    const pace: Pace | null = this.me.pace();

    if (pace !== null) {
      await this.api.changePace(code, pace);
    }

    await this.goTo(code);
  }

  private async withName(action: (name: string) => Promise<void>): Promise<void> {
    const name: string = this.me.name().trim();

    if (name === '') {
      this.notices.show(TEXTS.refusals.NameMissing);

      return;
    }

    this.isBusy.set(true);
    await action(name);
    this.isBusy.set(false);
  }
}
