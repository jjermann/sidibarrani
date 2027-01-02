import { effect, signal, WritableSignal } from '@angular/core';

/**
 * A signal that this browser remembers.
 *
 * @param isKnown whether this version still has words for what is in there
 */
export function stored<T>(key: string, initial: T, isKnown: (value: T) => boolean = () => true): WritableSignal<T> {
  const value: WritableSignal<T> = signal(read(key, initial, isKnown));

  effect(() => {
    localStorage.setItem(key, JSON.stringify(value()));
  });

  return value;
}

// An older version may have left something else here. That must not keep the app from starting: then it is as if nothing was there.
function read<T>(key: string, initial: T, isKnown: (value: T) => boolean): T {
  try {
    const value: T | null = JSON.parse(localStorage.getItem(key) ?? 'null') as T | null;

    return value !== null && typeof value === typeof initial && isKnown(value) ? value : initial;
  } catch {
    return initial;
  }
}
