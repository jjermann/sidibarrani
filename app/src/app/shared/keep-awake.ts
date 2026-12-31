import { DestroyRef, inject } from '@angular/core';

/** Keeps the screen on while the component lives: nobody wants to unlock the phone before every card. */
export function keepAwake(): void {
  let lock: WakeLockSentinel | null = null;

  const request: () => void = () => {
    if ('wakeLock' in navigator && document.visibilityState === 'visible') {
      navigator.wakeLock.request('screen').then(
        (granted: WakeLockSentinel) => {
          lock = granted;
        },
        () => undefined,
      );
    }
  };

  request();
  document.addEventListener('visibilitychange', request);
  inject(DestroyRef).onDestroy(() => {
    document.removeEventListener('visibilitychange', request);
    void lock?.release();
  });
}
