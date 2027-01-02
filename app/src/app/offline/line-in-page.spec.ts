import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Line, Stream } from '../api/line';
import { OtherHalf } from '../api/other-half';
import { Notices } from '../shared/notices';
import { settle } from '../testing/page';
import { KeptFiles } from './kept-files';
import { LineInPage } from './line-in-page';
import { FromTables, ToTables } from './messages';

const KEPT: string = 'sidibarrani.kept';
const LOST: string = 'sidibarrani.lost';

/** The worker with the tables, played by the spec. */
class TablesStub {
  public onmessage: ((event: { data: FromTables }) => void) | null = null;
  public onerror: (() => void) | null = null;
  public readonly heard: ToTables[] = [];
  public isTerminated: boolean = false;

  public postMessage(message: ToTables): void {
    this.heard.push(message);
  }

  public terminate(): void {
    this.isTerminated = true;
  }

  public say(message: FromTables): void {
    this.onmessage?.({ data: message });
  }

  public answer(answer: string): void {
    this.say({ kind: 'answer', id: (this.heard.at(-1) as { id: number }).id, answer });
  }
}

describe('LineInPage', () => {
  /** Every worker that was started, the newest last. */
  let started: TablesStub[];
  let areFilesNew: WritableSignal<boolean>;
  let hasNewVersion: WritableSignal<boolean>;
  /** How often somebody wanted the new version. */
  let updates: number;

  const line = (): Line => TestBed.inject(Line);

  beforeEach(() => {
    started = [];
    areFilesNew = signal(false);
    hasNewVersion = signal(false);
    updates = 0;
    vi.stubGlobal(
      'Worker',
      class extends TablesStub {
        public constructor() {
          super();
          started.push(this);
        }
      },
    );
    TestBed.configureTestingModule({
      providers: [
        { provide: Line, useClass: LineInPage },
        { provide: KeptFiles, useValue: { areNew: areFilesNew, hasNewVersion, update: () => updates++ } },
      ],
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it.each([
    { answer: '200{"code":"ABC234"}', status: 200, text: '{"code":"ABC234"}' },
    { answer: '204', status: 204, text: '' },
    { answer: '409{"refusal":"TooLate"}', status: 409, text: '{"refusal":"TooLate"}' },
  ])('should give the answer $answer of the tables like a server', async ({ answer, status, text }) => {
    const response: Promise<Response> = line().request('/api/rooms/ABC234/commands', { method: 'POST', body: '{"do":"Leave"}' });
    started[0]!.answer(answer);

    expect(started[0]!.heard.at(-1)).toMatchObject({
      kind: 'request',
      method: 'POST',
      path: '/api/rooms/ABC234/commands',
      body: '{"do":"Leave"}',
    });
    expect((await response).status).toBe(status);
    expect(await (await response).text()).toBe(text);
  });

  it("should remember what was in the way to the friends, so that it does not change before one's eyes with every start", async () => {
    let asked: number = 0;
    vi.stubGlobal('fetch', () => {
      asked++;

      return asked === 1 ? Promise.resolve(new Response('', { status: 404 })) : new Promise(() => undefined);
    });
    const wayToFriends = (): OtherHalf => TestBed.runInInjectionContext(() => line().otherHalf());
    const first: OtherHalf = wayToFriends();
    const atFirst: string = first.obstacle();
    await expect.poll(first.obstacle).toBe('NotHere');
    await settle();

    const next: OtherHalf = wayToFriends();
    await expect.poll(() => asked).toBe(2);

    expect(atFirst).toBe('');
    expect(next.obstacle(), 'before anybody has answered').toBe('NotHere');
  });

  it('should take the decks from the files beside the page', async () => {
    const asked: string[] = [];
    vi.stubGlobal('fetch', (url: string) => {
      asked.push(url);

      return Promise.resolve(Response.json([{ key: 'french-bellot' }]));
    });

    const response: Response = await line().request('/api/decks');

    expect(await response.json()).toEqual([{ key: 'french-bellot' }]);
    expect(asked).toEqual(['decks/decks.json']);
  });

  it('should show the screens of a table until its stream is closed', () => {
    const screens: unknown[] = [];
    const stream: Stream = line().open('/api/rooms/ABC234/stream');
    stream.onmessage = ({ data }: MessageEvent): void => {
      screens.push(data);
    };
    const { id } = started[0]!.heard.at(-1) as { id: number };

    started[0]!.say({ kind: 'screen', id, screen: 'first' });
    stream.close();
    started[0]!.say({ kind: 'screen', id, screen: 'second' });

    expect(screens).toEqual(['first']);
    expect(started[0]!.heard.slice(1)).toEqual([
      { kind: 'open', id, code: 'ABC234' },
      { kind: 'close', id },
    ]);
  });

  it('should end the stream of a table that is not there', () => {
    const stream: Stream = line().open('/api/rooms/GONE23/stream');
    let isOver: boolean = false;
    stream.onerror = (): void => {
      isOver = true;
    };

    started[0]!.say({ kind: 'gone', id: (started[0]!.heard.at(-1) as { id: number }).id });

    expect(isOver).toBe(true);
    expect(stream.readyState).toBe(EventSource.CLOSED);
  });

  it('should start with the table that was kept, and keep the newest one until it was left', () => {
    localStorage.setItem(KEPT, 'the last visit');
    line();

    started[0]!.say({ kind: 'keep', table: 'a card later' });
    const during: string | null = localStorage.getItem(KEPT);
    started[0]!.say({ kind: 'keep', table: null });

    expect(started[0]!.heard[0]).toMatchObject({ kind: 'start', kept: 'the last visit' });
    expect(during).toBe('a card later');
    expect(localStorage.getItem(KEPT)).toBeNull();
  });

  it('should put a table aside that cannot be put back, and say so until the next one', () => {
    localStorage.setItem(KEPT, 'older rules');

    line();
    started[0]!.say({ kind: 'lost' });
    const news: string | undefined = line().news()?.text;
    const kept: string | null = localStorage.getItem(KEPT);
    started[0]!.say({ kind: 'keep', table: 'a new game' });

    expect(news).toBe('Dein angefangenes Spiel liess sich leider nicht wiederherstellen.');
    expect(kept).toBeNull();
    expect(localStorage.getItem(LOST)).toBe('older rules');
    expect(line().news()).toBeNull();
  });

  it.each([
    {
      when: 'the tables do not start',
      happen: (tables: TablesStub) => {
        tables.say({ kind: 'failed' });
      },
    },
    { when: 'the worker itself is missing', happen: (tables: TablesStub) => tables.onerror?.() },
  ])('should answer with an error and start anew with the next request when $when', async ({ happen }) => {
    localStorage.setItem(KEPT, 'a running game');
    const stream: Stream = line().open('/api/rooms/ABC234/stream');
    const failed: Promise<Response> = line().request('/api/rules');

    happen(started[0]!);
    const isStreamOver: boolean = stream.readyState === EventSource.CLOSED;
    const next: Promise<Response> = line().request('/api/rules');
    // One failure is often told more than once, also by a worker nobody listens to any more.
    happen(started[0]!);
    started[1]!.answer('200{}');

    expect((await failed).status).toBe(500);
    expect(isStreamOver).toBe(true);
    expect(TestBed.inject(Notices).current()).toBe('Das hat nicht geklappt.');
    expect(started.map((tables) => tables.isTerminated)).toEqual([true, false]);
    expect(started[1]!.heard[0]).toMatchObject({ kind: 'start', kept: 'a running game' });
    expect((await next).status).toBe(200);
  });

  it('should keep nothing more once the app has ended here, because another window goes on with the game', () => {
    line();
    started[0]!.say({ kind: 'keep', table: 'played here' });

    TestBed.resetTestingModule();
    started[0]!.say({ kind: 'keep', table: 'played on' });

    expect(started[0]!.isTerminated).toBe(true);
    expect(localStorage.getItem(KEPT)).toBe('played here');
  });

  it('should tell when the app needs no internet any more', () => {
    const before = line().news();

    areFilesNew.set(true);

    expect(before).toBeNull();
    expect(line().news()).toEqual({ text: 'Ab jetzt geht es auch ohne Internet.', button: null });
  });

  it('should tell of a new version that is ready, and take it with a touch', () => {
    hasNewVersion.set(true);

    line().news()?.button?.press();

    expect(line().news()?.text).toBe('Neue Version bereit');
    expect(line().news()?.button?.text).toBe('Aktualisieren');
    expect(updates).toBe(1);
  });
});
