import { computed, DestroyRef, inject, Signal, signal, WritableSignal, Service } from '@angular/core';
import { Line, News, Stream } from '../api/line';
import { Obstacle, OtherHalf, wayTo } from '../api/other-half';
import { Deck } from '../api/types';
import { Notices } from '../shared/notices';
import { stored } from '../shared/stored';
import { TEXTS } from '../texts/texts';
import { KeptFiles } from './kept-files';
import { FromTables, ToTables } from './messages';

const KEPT_TABLE: string = 'sidibarrani.kept';
/** A table that cannot be put back stays here, for whoever looks for the reason. */
const LOST_TABLE: string = 'sidibarrani.lost';
const ROOM_STREAM: RegExp = /^\/api\/rooms\/(\w+)\/stream$/;
/** Three digits of status, then the answer. */
const STATUS_LENGTH: number = 3;
const EMPTY: number = 204;
/** What a server answers that fails: the app then says that it did not work. */
const FAILED: string = '500{}';

/**
 * The tables inside the page: the same rules, rooms and AIs as on a server, in a worker, so that an AI that thinks does not freeze what one
 * sees. The app does not notice the difference. The running game is kept in the browser, because a phone closes pages it needs no more.
 */
@Service({ autoProvided: false })
export class LineInPage extends Line {
  private readonly files: KeptFiles = inject(KeptFiles);
  private readonly notices: Notices = inject(Notices);
  private readonly isTableLost: WritableSignal<boolean> = signal(false);
  private readonly waiting: Map<number, (answer: string) => void> = new Map<number, (answer: string) => void>();
  private readonly streams: Map<number, StreamInPage> = new Map<number, StreamInPage>();
  private readonly updating: News['button'] = {
    text: TEXTS.offline.update,
    press: () => {
      this.files.update();
    },
  };
  private last: number = 0;
  private tables: Worker | null = this.start();

  public override readonly isShared: boolean = false;
  public override readonly news: Signal<News | null> = computed(() =>
    this.isTableLost()
      ? { text: TEXTS.offline.tableLost, button: null }
      : this.files.hasNewVersion()
        ? { text: TEXTS.offline.newVersion, button: this.updating }
        : this.files.areNew()
          ? { text: TEXTS.offline.stored, button: null }
          : null,
  );

  public constructor() {
    super();
    inject(DestroyRef).onDestroy(() => {
      this.stop();
    });
  }

  public override async request(url: string, request: RequestInit = {}): Promise<Response> {
    // The decks are files beside the page and no business of the tables.
    if (url === '/api/decks') {
      return Response.json((await (await fetch('decks/decks.json')).json()) as Deck[]);
    }

    const id: number = ++this.last;
    const answer: string = await new Promise<string>((resolve) => {
      this.waiting.set(id, resolve);
      this.send({
        kind: 'request',
        id,
        method: request.method ?? 'GET',
        path: url,
        body: (request.body as string | null | undefined) ?? '',
      });
    });
    const status: number = Number(answer.slice(0, STATUS_LENGTH));

    return new Response(status === EMPTY ? null : answer.slice(STATUS_LENGTH), { status });
  }

  public override open(url: string): Stream {
    const code: string = ROOM_STREAM.exec(url)?.[1] ?? '';
    const id: number = ++this.last;
    const stream: StreamInPage = new StreamInPage(() => {
      this.streams.delete(id);
      this.tables?.postMessage({ kind: 'close', id } satisfies ToTables);
    });
    this.streams.set(id, stream);
    this.send({ kind: 'open', id, code });

    return stream;
  }

  /**
   * These files may come from our server or from a host like GitHub Pages, where there is none. What was in the way last time is most likely
   * still there: so nothing changes before one's eyes with every start.
   */
  public override otherHalf(): OtherHalf {
    return wayTo(
      '../',
      '../api/rooms',
      stored<Obstacle | ''>('sidibarrani.wayToFriends', '', (obstacle: Obstacle | '') => obstacle in TEXTS.start.obstacles),
    );
  }

  private start(): Worker {
    const tables: Worker = new Worker(new URL('./tables.worker', import.meta.url), { type: 'module' });
    tables.onmessage = ({ data }: MessageEvent<FromTables>): void => {
      // What a worker still says that was given up counts no more.
      if (tables === this.tables) {
        this.receive(data);
      }
    };
    tables.onerror = (): void => {
      if (tables === this.tables) {
        this.giveUp();
      }
    };
    tables.postMessage({ kind: 'start', kept: localStorage.getItem(KEPT_TABLE), base: document.baseURI } satisfies ToTables);

    return tables;
  }

  /** Nothing more is heard of these tables, and nothing more is kept. */
  private stop(): void {
    this.tables?.terminate();
    this.tables = null;
  }

  /** The next request starts tables that were stopped anew, with the game as it was kept. */
  private send(message: ToTables): void {
    this.tables ??= this.start();
    this.tables.postMessage(message);
  }

  /** The tables do not start, or have broken down. Nobody must wait for them for ever. */
  private giveUp(): void {
    this.stop();
    this.notices.show(TEXTS.errors.unexpected);
    this.waiting.forEach((answer: (answer: string) => void) => {
      answer(FAILED);
    });
    this.waiting.clear();
    this.streams.forEach((stream: StreamInPage) => {
      stream.end();
    });
    this.streams.clear();
  }

  private receive(message: FromTables): void {
    switch (message.kind) {
      case 'answer':
        this.waiting.get(message.id)?.(message.answer);
        this.waiting.delete(message.id);
        break;
      case 'screen':
        this.streams.get(message.id)?.show(message.screen);
        break;
      case 'gone':
        this.streams.get(message.id)?.end();
        break;
      case 'keep':
        this.keep(message.table);
        break;
      case 'lost':
        localStorage.setItem(LOST_TABLE, localStorage.getItem(KEPT_TABLE) ?? '');
        this.keep(null);
        this.isTableLost.set(true);
        break;
      case 'failed':
        this.giveUp();
        break;
    }
  }

  private keep(table: string | null): void {
    this.isTableLost.set(false);

    if (table === null) {
      localStorage.removeItem(KEPT_TABLE);
    } else {
      localStorage.setItem(KEPT_TABLE, table);
    }
  }
}

class StreamInPage implements Stream {
  public onopen: Stream['onopen'] = null;
  public onmessage: Stream['onmessage'] = null;
  public onerror: Stream['onerror'] = null;
  public readyState: number = EventSource.OPEN;

  public constructor(private readonly closed: () => void) {}

  public show(screen: string): void {
    this.onmessage?.call(null as never, new MessageEvent('message', { data: screen }));
  }

  /** The table is not there: nobody will send anything any more. */
  public end(): void {
    this.readyState = EventSource.CLOSED;
    this.onerror?.call(null as never, new Event('error'));
  }

  public close(): void {
    this.readyState = EventSource.CLOSED;
    this.closed();
  }
}
