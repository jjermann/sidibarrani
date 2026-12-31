import { DestroyRef, effect, inject, Signal, signal, untracked, WritableSignal } from '@angular/core';

const RETRY_AFTER_MS: number = 1500;
// The server repeats the newest value every 20 seconds: longer silence means that the connection is dead.
const SILENCE_MS: number = 45_000;

export interface Live<T> {
  /** The newest value, or null as long as there is none. */
  readonly value: Signal<T | null>;
  readonly isConnected: Signal<boolean>;
  /** The server does not know the address: trying again would not help. */
  readonly isGone: Signal<boolean>;
}

/**
 * Listens to a stream of whole values for as long as the component lives. The browser reconnects after a short interruption
 * by itself; this adds what it does not do: a phone that was locked, and a stream the server ended.
 */
export function live<T>(url: () => string | null): Live<T> {
  const value: WritableSignal<T | null> = signal<T | null>(null);
  const isConnected: WritableSignal<boolean> = signal(false);
  const isGone: WritableSignal<boolean> = signal(false);
  let source: EventSource | null = null;
  let retry: ReturnType<typeof setTimeout> | undefined;
  let silence: ReturnType<typeof setTimeout> | undefined;

  const close: () => void = () => {
    clearTimeout(retry);
    retry = undefined;
    clearTimeout(silence);
    source?.close();
    source = null;
    isConnected.set(false);
  };

  const open: (address: string) => void = (address: string) => {
    close();
    const opened: EventSource = new EventSource(address);
    source = opened;
    opened.onopen = (): void => {
      isConnected.set(true);
    };
    opened.onmessage = (event: MessageEvent<string>): void => {
      isConnected.set(true);
      clearTimeout(silence);
      silence = setTimeout(() => {
        open(address);
      }, SILENCE_MS);
      value.set(JSON.parse(event.data) as T);
    };
    opened.onerror = (): void => {
      isConnected.set(false);

      if (opened.readyState === EventSource.CLOSED) {
        retry = setTimeout(() => void openAgain(address), RETRY_AFTER_MS);
      }
    };
  };

  const openAgain: (address: string) => Promise<void> = async (address: string) => {
    const answer: Response | null = await fetch(address.replace(/\/stream$/, '')).catch(() => null);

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

  // A stream that lived through a locked phone may look open and be dead, so it is always opened again.
  const wakeUp: () => void = () => {
    const address: string | null = untracked(url);

    if (document.visibilityState === 'visible' && address !== null) {
      open(address);
    }
  };

  effect(() => {
    const address: string | null = url();
    value.set(null);
    isGone.set(false);

    if (address === null) {
      close();
    } else {
      open(address);
    }
  });

  document.addEventListener('visibilitychange', wakeUp);
  inject(DestroyRef).onDestroy(() => {
    document.removeEventListener('visibilitychange', wakeUp);
    close();
  });

  return { value, isConnected, isGone };
}
