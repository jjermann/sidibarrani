import { Injectable, WritableSignal } from '@angular/core';
import { Pace } from '../api/types';
import { stored } from './stored';

/** What this browser knows about the person in front of it. Who they are to the server is a cookie no script can read. */
@Injectable({ providedIn: 'root' })
export class Me {
  public readonly name: WritableSignal<string> = stored('sidibarrani.name', '');
  /** The pace this person chose last, for the next table they open; null if they never did. */
  public readonly pace: WritableSignal<Pace | null> = stored<Pace | null>('sidibarrani.pace', null);
}
