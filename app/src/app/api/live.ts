import { DestroyRef, effect, inject, Signal, signal, untracked, WritableSignal } from '@angular/core';
import { Line, Stream } from './line';

const RETRY_AFTER_MS: number = 1500;
// The server repeats the newest value every 20 seconds: longer silence means that the connection is dead.
const SILENCE_MS: number = 45_000;
const NETWORK_CHANGES: string[] = ['online', 'offline'];

export interface Live<T> {
  /** The newest value, or null as long as there is none. */
  readonly value: Signal<T | null>;
  /** Whether the line stands; null as long as it is being opened and nobody knows. */
  readonly isConnected: Signal<boolean | null>;
  /** The server does not know the address: trying again would not help. */
  readonly isGone: Signal<boolean>;
  /** Opens the stream anew, which also tells the server that somebody is there. */
  reopen(): void;
}

/**
 * Listens to a stream of whole values for as long as the component lives. The browser reconnects after a short interruption
 * by itself; this adds what it does not do: a phone that was locked, a line that died without a word, and a stream the server
 * ended.
 */
export function live<T>(url: () => string | null): Live<T> {
  const line: Line = inject(Line);
  const value: WritableSignal<T | null> = signal<T | null>(null);
  const isConnected: WritableSignal<boolean | null> = signal<boolean | null>(null);
  const isGone: WritableSignal<boolean> = signal(false);
  let source: Stream | null = null;
  let retry: ReturnType<typeof setTimeout> | undefined;
  let silence: ReturnType<typeof setTimeout> | undefined;

  const close: () => void = () => {
    clearTimeout(retry);
    retry = undefined;
    clearTimeout(silence);
    source?.close();
    source = null;
    // A line that could not be opened stays broken until one is there: nobody should see every try.
    isConnected.update((was: boolean | null) => (was === false ? was : null));
  };

  const open: (address: string) => void = (address: string) => {
    close();
    const opened: Stream = line.open(address);
    const expectNews: () => void = () => {
      clearTimeout(silence);
      silence = setTimeout(() => {
        open(address);
      }, SILENCE_MS);
    };

    source = opened;
    expectNews();
    opened.onopen = (): void => {
      isConnected.set(true);
    };
    opened.onmessage = (event: MessageEvent<string>): void => {
      isConnected.set(true);
      expectNews();
      value.set(JSON.parse(event.data) as T);
    };
    opened.onerror = (): void => {
      // At the first failure the server is asked at once: perhaps there is nothing at this address, and then nobody has to hope.
      const pause: number = isConnected() === false ? RETRY_AFTER_MS : 0;
      isConnected.set(false);

      if (opened.readyState === EventSource.CLOSED) {
        retry = setTimeout(() => void openAgain(address), pause);
      }
    };
  };

  const openAgain: (address: string) => Promise<void> = async (address: string) => {
    const answer: Response | null = await line.request(address.replace(/\/stream$/, '')).catch(() => null);

    // The page was left, or the stream opened again, while the server was asked.
    if (retry === undefined) {
      return;
    }

    if (answer?.status === 404) {
      isGone.set(true);
    } else {
      open(address);
    }
  };

  const reopen: () => void = () => {
    const address: string | null = untracked(url);

    if (address !== null) {
      isConnected.set(null);
      open(address);
    }
  };

  // A stream that lived through a locked phone or a change of the network may look open and be dead, so it is always opened again.
  const wakeUp: () => void = () => {
    if (document.visibilityState === 'visible') {
      reopen();
    }
  };

  effect(() => {
    const address: string | null = url();
    value.set(null);
    isConnected.set(null);
    isGone.set(false);

    if (address === null) {
      close();
    } else {
      open(address);
    }
  });

  document.addEventListener('visibilitychange', wakeUp);
  NETWORK_CHANGES.forEach((change: string) => {
    window.addEventListener(change, wakeUp);
  });
  inject(DestroyRef).onDestroy(() => {
    document.removeEventListener('visibilitychange', wakeUp);
    NETWORK_CHANGES.forEach((change: string) => {
      window.removeEventListener(change, wakeUp);
    });
    close();
  });

  return { value, isConnected, isGone, reopen };
}
