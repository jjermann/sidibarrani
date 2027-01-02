import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { KeptFiles } from './kept-files';

@Component({ template: '' })
class SomePage {}

/** One version of the app, as the browser sees its `sw.js`. */
class VersionStub extends EventTarget {
  public state: ServiceWorkerState = 'installing';

  public constructor(private readonly takeOver: () => void) {
    super();
  }

  public postMessage(): void {
    this.takeOver();
  }

  public become(state: ServiceWorkerState): void {
    this.state = state;
    this.dispatchEvent(new Event('statechange'));
  }
}

/** The app at its address, as far as this browser knows it. */
class RegistrationStub extends EventTarget {
  public installing: VersionStub | null = null;
  public waiting: VersionStub | null = null;
  public isOnline: boolean = true;
  /** How often somebody has asked for one. */
  public updates: number = 0;

  public constructor(private readonly takeOver: () => void) {
    super();
  }

  public update(): Promise<void> {
    this.updates++;

    if (!this.isOnline) {
      return Promise.reject(new TypeError('no internet'));
    }

    return Promise.resolve();
  }

  /** Fetches a new version, as a browser also does by itself. */
  public install(): void {
    const version: VersionStub = new VersionStub(this.takeOver);
    this.installing = version;
    this.dispatchEvent(new Event('updatefound'));
    this.installing = null;
    this.waiting = version;
    version.become('installed');
  }
}

class ServiceWorkersStub extends EventTarget {
  public controller: object | null = {};
  /** How often everything was to be kept. */
  public registrations: number = 0;
  public readonly ready: Promise<void> = Promise.resolve();
  public readonly registration: RegistrationStub = new RegistrationStub(() => {
    this.dispatchEvent(new Event('controllerchange'));
  });

  public register(): Promise<unknown> {
    this.registrations++;

    return Promise.resolve(this.registration);
  }
}

describe('KeptFiles', () => {
  let browser: ServiceWorkersStub;
  let restarts: number;
  /** How often the browser was asked not to throw anything away. */
  let requests: number;

  const files = (): KeptFiles => TestBed.inject(KeptFiles);
  const keep = (started: Promise<unknown> = Promise.resolve()): Promise<void> =>
    files().keep(started, () => {
      restarts++;
    });
  const goTo = (address: string): Promise<boolean> => TestBed.inject(Router).navigateByUrl(address);
  const become = (state: DocumentVisibilityState): void => {
    vi.spyOn(Document.prototype, 'visibilityState', 'get').mockReturnValue(state);
    document.dispatchEvent(new Event('visibilitychange'));
  };

  beforeEach(async () => {
    restarts = 0;
    requests = 0;
    browser = new ServiceWorkersStub();
    vi.spyOn(Navigator.prototype, 'serviceWorker', 'get').mockReturnValue(browser as unknown as ServiceWorkerContainer);
    vi.spyOn(StorageManager.prototype, 'persist').mockImplementation(() => {
      requests++;

      return Promise.resolve(true);
    });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: '', component: SomePage },
          { path: 'tisch/:code', component: SomePage },
        ]),
      ],
    });
    await goTo('/');
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it.each([
    { visit: 'the first visit', controller: null, areNew: true },
    { visit: 'a later visit', controller: {}, areNew: false },
  ])('should say on $visit whether the files are new: $areNew', async ({ controller, areNew }) => {
    browser.controller = controller;

    await keep();

    expect(files().areNew()).toBe(areNew);
    expect(files().hasNewVersion()).toBe(false);
    expect(requests).toBe(1);
  });

  it('should fetch everything only after the tables on the first visit, and wait for nothing later', async () => {
    const never = new Promise<void>(() => undefined);
    browser.controller = null;

    void keep(never);
    await new Promise((resolve) => setTimeout(resolve));
    const onTheFirstVisit: number = browser.registrations;
    browser.controller = {};
    await keep(never);

    expect(onTheFirstVisit).toBe(0);
    expect(browser.registrations).toBe(1);
  });

  it('should only say that a new version is ready, and let it take over when somebody wants it', async () => {
    await keep();

    browser.registration.install();
    const isOffered: boolean = files().hasNewVersion();
    await goTo('/tisch/ABC234');
    await goTo('/');
    become('visible');
    const byItself: number = restarts;
    files().update();

    expect(isOffered).toBe(true);
    expect(byItself).toBe(0);
    expect(restarts).toBe(1);
  });

  it.each([
    { when: 'in the middle of a game', address: '/tisch/ABC234' },
    { when: 'when somebody comes with one tap from the other half, and wants to play at once', address: '/?play' },
  ])('should let a new version that nobody wanted take over with the next start, but not $when', async ({ address }) => {
    browser.registration.install();

    await goTo(address);
    await keep();
    const atFirst: number = restarts;
    const isOffered: boolean = files().hasNewVersion();
    await goTo('/');
    await keep();

    expect(atFirst).toBe(0);
    expect(isOffered).toBe(true);
    expect(restarts).toBe(1);
  });

  it('should look for a new version when the app comes into view, without a word when there is no internet', async () => {
    browser.registration.isOnline = false;
    await keep();

    become('visible');

    expect(browser.registration.updates).toBe(1);
  });

  // WebKit would never look again, not even on the next visit.
  it('should not look for a new version when the page is on its way out', async () => {
    await keep();

    become('hidden');

    expect(browser.registration.updates).toBe(0);
  });
});
