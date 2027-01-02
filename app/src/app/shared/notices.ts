import { Signal, Service } from '@angular/core';
import { passing, Passing } from './passing';

const VISIBLE_FOR_MS: number = 3500;

/** One short message at a time, at the edge of the screen. */
@Service()
export class Notices {
  private readonly newest: Passing<string> = passing<string>();

  public readonly current: Signal<string | null> = this.newest.current;

  public show(text: string): void {
    this.newest.show(text, VISIBLE_FOR_MS);
  }
}
