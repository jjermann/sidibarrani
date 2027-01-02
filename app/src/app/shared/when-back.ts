import { DestroyRef, inject } from '@angular/core';

const NETWORK_CHANGES: string[] = ['online', 'offline'];

/** Calls whenever the page comes into view again or the network has changed, for as long as whoever wants that lives. */
export function whenBack(call: () => void): void {
  const wakeUp: () => void = () => {
    if (document.visibilityState === 'visible') {
      call();
    }
  };

  document.addEventListener('visibilitychange', wakeUp);
  NETWORK_CHANGES.forEach((change: string) => {
    window.addEventListener(change, wakeUp);
  });
  inject(DestroyRef).onDestroy(() => {
    document.removeEventListener('visibilitychange', wakeUp);
    NETWORK_CHANGES.forEach((change: string) => {
      window.removeEventListener(change, wakeUp);
    });
  });
}
