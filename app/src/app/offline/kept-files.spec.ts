import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Notices } from '../shared/notices';
import { KeptFiles } from './kept-files';

@Component({ template: '' })
class SomePage {}

/** Where the page notes that it asks whoever saves data. */
const ASKS: string = 'sidibarrani-asks';

type NavigatorWithLine = Navigator & { readonly connection: { readonly saveData: boolean } };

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
  /** Whether a new version is published. */
  public isNewOneOut: boolean = false;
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

    if (this.isNewOneOut && this.waiting === null) {
      void this.install();
    }

    return Promise.resolve();
  }

  /** A browser does so by itself too. Whether anything is fetched then is decided in `sw.js`. */
  public async install(): Promise<void> {
    const version: VersionStub = this.begin();

    if (this.isOnline && !(await caches.has(ASKS))) {
      this.finish(version);
    } else {
      this.installing = null;
      version.become('redundant');
    }
  }

  public begin(): VersionStub {
    const version: VersionStub = new VersionStub(this.takeOver);
    this.installing = version;
    this.dispatchEvent(new Event('updatefound'));

    return version;
  }

  public finish(version: VersionStub): void {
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
  const saveData = (isSaving: boolean): void => {
    vi.spyOn(Navigator.prototype as NavigatorWithLine, 'connection', 'get').mockReturnValue({ saveData: isSaving });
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

  afterEach(async () => {
    vi.restoreAllMocks();
    await caches.delete(ASKS);
  });

  it.each([
    { visit: 'the first visit', controller: null, areNew: true },
    { visit: 'a later visit', controller: {}, areNew: false },
  ])('should say on $visit whether the files are new: $areNew', async ({ controller, areNew }) => {
    browser.controller = controller;

    await keep();

    expect(files().areNew()).toBe(areNew);
    expect(files().newVersion()).toBeNull();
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

    await browser.registration.install();
    const offered = files().newVersion();
    await goTo('/tisch/ABC234');
    await goTo('/');
    become('visible');
    const byItself: number = restarts;
    await files().update();

    expect(offered).toBe('ready');
    expect(byItself).toBe(0);
    expect(restarts).toBe(1);
  });

  it('should let a new version that nobody wanted take over with the next start, but not in the middle of a game', async () => {
    await browser.registration.install();

    await goTo('/tisch/ABC234');
    await keep();
    const inTheGame: number = restarts;
    const offered = files().newVersion();
    await goTo('/');
    await keep();

    expect(inTheGame).toBe(0);
    expect(offered).toBe('ready');
    expect(restarts).toBe(1);
  });

  describe('when somebody saves data', () => {
    /** There is a new version, and `sw.js` has refused to fetch it. */
    async function offered(): Promise<void> {
      await expect.poll(() => files().newVersion()).toBe('available');
      await expect.poll(() => browser.registration.installing).toBeNull();
    }

    beforeEach(() => {
      saveData(true);
      browser.registration.isNewOneOut = true;
    });

    it('should only say that there is a new version, and fetch it when they want it', async () => {
      await keep();
      await offered();
      const fetchedByItself: VersionStub | null = browser.registration.waiting;

      const wanted: Promise<void> = files().update();
      const meanwhile = files().newVersion();
      await wanted;

      await expect.poll(() => restarts).toBe(1);
      expect(fetchedByItself).toBeNull();
      expect(meanwhile).toBe('coming');
    });

    it('should note that it asks, and when, because the note of a page that no longer starts must not count for ever', async () => {
      const before: number = Date.now();

      await keep();

      const note: Response | undefined = await caches.match('note', { cacheName: ASKS });
      expect(Number(await note?.text())).toBeGreaterThanOrEqual(before);
    });

    it('should let it take over with the touch also where the browser has begun to fetch it unasked', async () => {
      browser.registration.isNewOneOut = false;
      await keep();
      const unasked: VersionStub = browser.registration.begin();

      await files().update();
      const meanwhile = files().newVersion();
      browser.registration.finish(unasked);

      expect(meanwhile).toBe('coming');
      expect(restarts).toBe(1);
    });

    it('should not take it into a game that has begun meanwhile, but offer it afterwards', async () => {
      await keep();
      await offered();

      void files().update();
      await goTo('/tisch/ABC234');

      await expect.poll(() => files().newVersion()).toBe('ready');
      expect(restarts).toBe(0);
    });

    it('should fetch it also if they look at something else meanwhile', async () => {
      await keep();
      await offered();

      const wanted: Promise<void> = files().update();
      become('visible');
      await wanted;

      await expect.poll(() => restarts).toBe(1);
    });

    it('should say that it did not work when there is no internet, and offer it again', async () => {
      await keep();
      await offered();

      browser.registration.isOnline = false;
      await files().update();

      expect(files().newVersion()).toBe('available');
      expect(TestBed.inject(Notices).current()).toBe('Das hat nicht geklappt.');
      expect(restarts).toBe(0);
    });

    it('should say nothing more when the new version has been taken back', async () => {
      await keep();
      await offered();

      browser.registration.isNewOneOut = false;
      await files().update();

      expect(files().newVersion()).toBeNull();
    });

    it('should fetch it by itself once they do not save any more', async () => {
      await keep();
      await offered();

      saveData(false);
      become('visible');

      await expect.poll(() => files().newVersion()).toBe('ready');
      expect(restarts).toBe(0);
    });
  });

  it('should look for a new version when the app comes into view, without a word when there is no internet', async () => {
    browser.registration.isOnline = false;
    await keep();

    become('visible');

    await expect.poll(() => browser.registration.updates).toBe(1);
    expect(TestBed.inject(Notices).current()).toBeNull();
  });

  // WebKit would never look again, not even on the next visit.
  it('should not look for a new version when the page is on its way out', async () => {
    await keep();

    become('hidden');
    await new Promise((resolve) => setTimeout(resolve, 50));

    expect(browser.registration.updates).toBe(0);
  });
});
