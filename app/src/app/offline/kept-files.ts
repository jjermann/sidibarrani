import { Location } from '@angular/common';
import { DestroyRef, inject, Injectable, Signal, signal, WritableSignal } from '@angular/core';

const START_PAGE: string = '';

/** The files of the app on this device, kept by `offline/sw.js`. */
@Injectable({ providedIn: 'root' })
export class KeptFiles {
  private readonly location: Location = inject(Location);
  private readonly destroyRef: DestroyRef = inject(DestroyRef);
  private readonly cameNow: WritableSignal<boolean> = signal(false);
  private readonly isNextReady: WritableSignal<boolean> = signal(false);
  private registration: ServiceWorkerRegistration | null = null;
  private restart: () => void = () => undefined;

  /** All files have come during this visit, so from now on the app needs no internet. Later that is no news any more, and false. */
  public readonly areNew: Signal<boolean> = this.cameNow.asReadonly();
  /** A new version of the app is on this device and waits. */
  public readonly hasNewVersion: Signal<boolean> = this.isNextReady.asReadonly();

  /**
   * Keeps all files for the next visit. A new version comes in the background and then waits for somebody who wants it, or for the next
   * start of the app.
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

    // It has come during an earlier visit. Nobody is interrupted in the middle of a game.
    if (registration.waiting !== null && this.location.path() === START_PAGE) {
      this.update();

      return;
    }

    this.isNextReady.set(registration.waiting !== null);
    this.follow(registration.installing);
    registration.addEventListener('updatefound', () => {
      this.follow(registration.installing);
    });

    // A browser only looks when a page is loaded, and on a phone that may take weeks. Not on the way out: once a page asks for a new version
    // there, WebKit never looks for one again. And without internet there is none.
    const look: () => void = () => {
      if (document.visibilityState === 'visible') {
        registration.update().catch(() => undefined);
      }
    };
    document.addEventListener('visibilitychange', look);
    this.destroyRef.onDestroy(() => {
      document.removeEventListener('visibilitychange', look);
    });

    await navigator.serviceWorker.ready;
    this.cameNow.set(isFirstVisit);
    // Otherwise a browser that needs room may throw everything away, the running game too.
    await navigator.storage.persist();
  }

  /** Lets the version that waits take over, and starts anew with it. */
  public update(): void {
    navigator.serviceWorker.addEventListener('controllerchange', this.restart, { once: true });
    this.registration?.waiting?.postMessage('take over');
  }

  /** What becomes of a version that was just found. The very first one is not new. */
  private follow(found: ServiceWorker | null): void {
    if (navigator.serviceWorker.controller !== null) {
      found?.addEventListener('statechange', () => {
        this.isNextReady.update((isReady: boolean) => isReady || found.state === 'installed');
      });
    }
  }
}
