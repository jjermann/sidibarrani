import { computed, Injectable, Signal, signal, WritableSignal } from '@angular/core';
import { Pace } from '../api/types';
import { stored } from './stored';

/** What this browser knows about the person in front of it. Who they are to the server is a cookie no script can read. */
@Injectable({ providedIn: 'root' })
export class Me {
  public readonly name: WritableSignal<string> = stored('sidibarrani.name', '');
  /** The table this person sat down at last, for the way back; empty if they left it. */
  public readonly table: WritableSignal<string> = stored('sidibarrani.table', '');
  /** The pace this person chose last, for the next table they open; null if they never did. */
  public readonly pace: WritableSignal<Pace | null> = stored<Pace | null>('sidibarrani.pace', null);
  /** How often somebody needed the name and there was none. */
  public readonly asked: WritableSignal<number> = signal(0);
  public readonly isNameMissing: Signal<boolean> = computed(() => this.asked() > 0 && this.name().trim() === '');

  /** The name to play under, or null after asking for it. */
  public nameOrAsk(): string | null {
    const name: string = this.name().trim();

    if (name === '') {
      this.asked.update((times: number) => times + 1);
    }

    return name === '' ? null : name;
  }
}
