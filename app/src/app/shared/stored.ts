import { effect, signal, WritableSignal } from '@angular/core';

/** A signal that this browser remembers. */
export function stored<T>(key: string, initial: T): WritableSignal<T> {
  const value: WritableSignal<T> = signal((read(key) as T | null) ?? initial);

  effect(() => {
    localStorage.setItem(key, JSON.stringify(value()));
  });

  return value;
}

// What cannot be read was written by an older version, or by hand: then it is as if nothing was there.
function read(key: string): unknown {
  try {
    return JSON.parse(localStorage.getItem(key) ?? 'null');
  } catch {
    return null;
  }
}
