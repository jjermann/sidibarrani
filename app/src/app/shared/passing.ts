import { DestroyRef, inject, signal, Signal, WritableSignal } from '@angular/core';

export interface Passing<T> {
  /** What is shown, or null once its time is over. */
  readonly current: Signal<T | null>;
  show(value: T): void;
}

/** Something that is shown for a while and then goes by itself; the next one replaces it. */
export function passing<T>(visibleForMs: number): Passing<T> {
  const current: WritableSignal<T | null> = signal<T | null>(null);
  let timer: ReturnType<typeof setTimeout> | undefined;

  inject(DestroyRef).onDestroy(() => {
    clearTimeout(timer);
  });

  return {
    current: current.asReadonly(),
    show: (value: T): void => {
      clearTimeout(timer);
      current.set(value);
      timer = setTimeout(() => {
        current.set(null);
      }, visibleForMs);
    },
  };
}
