import { Injectable, Signal, signal } from '@angular/core';
import { OtherHalf, wayTo } from './other-half';

/** An open stream, as far as the app uses it: what a browser calls an `EventSource`. */
export type Stream = Pick<EventSource, 'onopen' | 'onmessage' | 'onerror' | 'readyState' | 'close'>;

/** What the start page has to tell, and what can be done about it with a touch. Nobody has to. */
export interface News {
  readonly text: string;
  readonly button: { readonly text: string; readonly press: () => void } | null;
}

/**
 * How a half of the app reaches its tables: here over the network, for friends. The half for playing alone has them inside the page
 * (`offline/`).
 */
@Injectable({ providedIn: 'root' })
export class Line {
  /** Whether its tables are for friends. Otherwise they are for one person alone, and those for friends are in the other half. */
  public readonly isShared: boolean = true;
  public readonly news: Signal<News | null> = signal<News | null>(null);

  public request(url: string, request?: RequestInit): Promise<Response> {
    return fetch(url, request);
  }

  public open(url: string): Stream {
    return new EventSource(url);
  }

  public otherHalf(): OtherHalf {
    return wayTo('app/#/', 'app/');
  }
}
