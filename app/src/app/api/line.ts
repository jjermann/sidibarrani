import { Injectable, Signal, signal } from '@angular/core';

/** An open stream, as far as the app uses it: what a browser calls an `EventSource`. */
export type Stream = Pick<EventSource, 'onopen' | 'onmessage' | 'onerror' | 'readyState' | 'close'>;

/** What the start page has to tell, and what can be done about it with a touch. Nobody has to. */
export interface News {
  readonly text: string;
  readonly button: { readonly text: string; readonly press: () => void } | null;
}

/** How the app reaches its tables: here over the network. The version for the phone has them inside the page (`offline/`). */
@Injectable({ providedIn: 'root' })
export class Line {
  /** Whether friends can come to a table at all. */
  public readonly canShare: boolean = true;
  public readonly news: Signal<News | null> = signal<News | null>(null);

  public request(url: string, request?: RequestInit): Promise<Response> {
    return fetch(url, request);
  }

  public open(url: string): Stream {
    return new EventSource(url);
  }
}
