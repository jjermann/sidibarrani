import { Location } from '@angular/common';
import { DestroyRef, inject, Injectable, Signal, signal, WritableSignal } from '@angular/core';
import { Notices } from '../shared/notices';
import { TEXTS } from '../texts/texts';

const START_PAGE: string = '';
/** Here it notes that it asks whoever saves data. For a month `offline/sw.js` then fetches no new version by itself. */
const ASKS: string = 'sidibarrani-asks';

/** A new version of the app: still somewhere else, on its way, or already on this device. */
export type NewVersion = 'available' | 'coming' | 'ready';

/** The files of the app on this device, kept by `offline/sw.js`. */
@Injectable({ providedIn: 'root' })
export class KeptFiles {
  private readonly location: Location = inject(Location);
  private readonly notices: Notices = inject(Notices);
  private readonly destroyRef: DestroyRef = inject(DestroyRef);
  private readonly cameNow: WritableSignal<boolean> = signal(false);
  private readonly next: WritableSignal<NewVersion | null> = signal<NewVersion | null>(null);
  private registration: ServiceWorkerRegistration | null = null;
  private restart: () => void = () => undefined;

  /** All files have come during this visit, so from now on the app needs no internet. Later that is no news any more, and false. */
  public readonly areNew: Signal<boolean> = this.cameNow.asReadonly();
  public readonly newVersion: Signal<NewVersion | null> = this.next.asReadonly();

  /**
   * Keeps all files for the next visit. A new version comes in the background and then waits for somebody who wants it, or for the next
   * start of the app. Where somebody saves data, it does not even come before they want it.
   *
   * @param started ends once the tables have started, or have failed to
   * @param restart loads the page anew
   */
  public async keep(started: Promise<unknown>, restart: () => void): Promise<void> {
    // Browsers only allow it with HTTPS, and on the computer itself.
    if (!('serviceWorker' in navigator)) {
      return;
    }

    const isFirstVisit: boolean = navigator.serviceWorker.controller === null;
    this.restart = restart;

    // Whoever comes for the first time waits for the tables. On a slow line they would take twice as long if everything came at once.
    if (isFirstVisit) {
      await started;
    }

    const registration: ServiceWorkerRegistration = await navigator.serviceWorker.register('sw.js');
    this.registration = registration;

    // It has come during an earlier visit.
    if (registration.waiting !== null && this.isOnStartPage()) {
      this.takeOver(registration.waiting);

      return;
    }

    this.next.set(registration.waiting === null ? null : 'ready');
    this.follow(registration.installing);
    registration.addEventListener('updatefound', () => {
      this.follow(registration.installing);
    });

    const look: () => void = () => void this.look();
    document.addEventListener('visibilitychange', look);
    this.destroyRef.onDestroy(() => {
      document.removeEventListener('visibilitychange', look);
    });

    await navigator.serviceWorker.ready;
    this.cameNow.set(isFirstVisit);
    // Otherwise a browser that needs room may throw everything away, the running game too.
    await navigator.storage.persist();

    // A browser looks for a new version by itself whenever a page is loaded. One that had to wait has come and gone before anybody listened.
    if (savesData() || (await caches.has(ASKS))) {
      await this.look();
    }
  }

  /** Somebody wants the new version now. */
  public async update(): Promise<void> {
    const registration: ServiceWorkerRegistration | null = this.registration;

    if (registration === null) {
      return;
    }

    if (registration.waiting !== null) {
      this.takeOver(registration.waiting);

      return;
    }

    this.next.set('coming');
    await caches.delete(ASKS);
    await registration.update().catch(() => {
      this.giveUp();
    });

    // It was there, and has been taken back meanwhile.
    if (this.next() === 'coming' && registration.installing === null) {
      this.next.set(null);
    }
  }

  /** A browser only looks when a page is loaded, and on a phone that may take weeks. */
  private async look(): Promise<void> {
    const registration: ServiceWorkerRegistration | null = this.registration;

    // One that is there or on its way is enough.
    if (registration?.installing !== null || registration.waiting !== null || this.next() === 'coming') {
      return;
    }

    if (savesData()) {
      await (await caches.open(ASKS)).put('note', new Response(String(Date.now())));
    } else {
      await caches.delete(ASKS);
    }

    // Not on the way out: once a page asks for a new version there, WebKit never looks for one again. And without internet there is none.
    if (document.visibilityState === 'visible') {
      await registration.update().catch(() => undefined);
    }
  }

  /** What becomes of a version that was just found. */
  private follow(found: ServiceWorker | null): void {
    // The very first one is not new.
    if (found === null || navigator.serviceWorker.controller === null) {
      return;
    }

    if (savesData() && this.next() !== 'coming') {
      this.next.set('available');
    }

    // Also where it should have waited: the browser may have begun to fetch it unasked, and a touch then only waits for the rest.
    found.addEventListener('statechange', () => {
      const isWanted: boolean = this.next() === 'coming';

      if (found.state === 'installed' && isWanted && this.isOnStartPage()) {
        this.takeOver(found);
      } else if (found.state === 'installed') {
        this.next.set('ready');
      } else if (found.state === 'redundant' && isWanted) {
        this.giveUp();
      }
    });
  }

  /** Nobody is interrupted in the middle of a game. */
  private isOnStartPage(): boolean {
    return this.location.path() === START_PAGE;
  }

  private takeOver(version: ServiceWorker): void {
    navigator.serviceWorker.addEventListener('controllerchange', this.restart, { once: true });
    version.postMessage('take over');
  }

  private giveUp(): void {
    this.next.set('available');
    this.notices.show(TEXTS.errors.unexpected);
  }
}

/** Whether somebody wants to save data. Safari does not tell. */
function savesData(): boolean {
  return (navigator as Navigator & { readonly connection?: { readonly saveData?: boolean } }).connection?.saveData === true;
}
