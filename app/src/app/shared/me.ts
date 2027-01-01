import { computed, Injectable, Signal, signal, WritableSignal } from '@angular/core';
import { AiLevel, OpenRoomRequest, Pace } from '../api/types';
import { stored } from './stored';

/**
 * Rules by their name, and with every value the own ones: a preset would otherwise no longer be one, for whoever chose it, as soon as it
 * gains a setting. The own ones are kept while a preset is chosen; null if there never were any.
 */
export type ChosenRules = Pick<OpenRoomRequest, 'preset' | 'rules'>;

/** What this browser knows about the person in front of it. Who they are to the server is a cookie no script can read. */
@Injectable({ providedIn: 'root' })
export class Me {
  public readonly name: WritableSignal<string> = stored('sidibarrani.name', '');
  /** The code of the table where this person plays alone, for the way back, and of the one with friends; empty if there is none. */
  public readonly alone: WritableSignal<string> = stored('sidibarrani.alone', '');
  public readonly friends: WritableSignal<string> = stored('sidibarrani.friends', '');
  /** What the next table this person opens begins with. Only the settings change it, and no table. */
  public readonly rules: WritableSignal<ChosenRules> = stored<ChosenRules>('sidibarrani.rules', { preset: 'House', rules: null });
  /** For every seat how well its AI plays. */
  public readonly levels: WritableSignal<AiLevel[]> = stored<AiLevel[]>('sidibarrani.levels', ['Strong', 'Strong', 'Strong', 'Strong']);
  /** Null if they never chose one. */
  public readonly pace: WritableSignal<Pace | null> = stored<Pace | null>('sidibarrani.pace', null);
  /** How often somebody needed the name and there was none. */
  public readonly asked: WritableSignal<number> = signal(0);
  public readonly isNameMissing: Signal<boolean> = computed(() => this.asked() > 0 && this.name().trim() === '');

  public tableOf(isShared: boolean): WritableSignal<string> {
    return isShared ? this.friends : this.alone;
  }

  /** The name to play under, or null after asking for it. */
  public nameOrAsk(): string | null {
    const name: string = this.name().trim();

    if (name === '') {
      this.asked.update((times: number) => times + 1);
    }

    return name === '' ? null : name;
  }
}
