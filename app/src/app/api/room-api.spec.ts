import { TestBed } from '@angular/core/testing';
import { Notices } from '../shared/notices';
import { createExampleRules } from '../testing/example-factories';
import { Reply, RoomApi } from './room-api';

describe('RoomApi', () => {
  let sent: { url: string; method: string | undefined; body: unknown }[];

  function serverAnswers(answer: () => Response): void {
    vi.stubGlobal('fetch', (url: string, request: RequestInit = {}) => {
      sent.push({ url, method: request.method, body: JSON.parse((request.body as string | null | undefined) ?? 'null') });

      return new Promise((resolve) => {
        resolve(answer());
      });
    });
  }

  beforeEach(() => {
    sent = [];
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('should send an answer with the moment it is meant for', async () => {
    serverAnswers(() => new Response(null, { status: 204 }));

    const isDone: boolean = await TestBed.inject(RoomApi).answer('ABC234', 38, 107);

    expect(isDone).toBe(true);
    expect(sent).toEqual([{ url: '/api/rooms/ABC234/commands', method: 'POST', body: { do: 'GiveAnswer', answer: 38, moment: 107 } }]);
  });

  it('should be ready for the rules this person sees', async () => {
    serverAnswers(() => new Response(null, { status: 204 }));

    await TestBed.inject(RoomApi).getReady('ABC234', true, createExampleRules({ target: 500 }));

    expect(sent).toEqual([
      {
        url: '/api/rooms/ABC234/commands',
        method: 'POST',
        body: { do: 'GetReady', isReady: true, rules: createExampleRules({ target: 500 }) },
      },
    ]);
  });

  it.each([
    { what: 'a table', answer: () => Response.json({ code: 'NEW234' }), expected: { value: 'NEW234', isRefused: false } },
    {
      what: 'a refusal',
      answer: () => Response.json({ refusal: 'SettingNotPossible' }, { status: 409 }),
      expected: { value: null, isRefused: true },
    },
    { what: 'words it does not understand', answer: () => Response.json({}, { status: 400 }), expected: { value: null, isRefused: true } },
    { what: 'a failure', answer: () => Response.json({}, { status: 500 }), expected: { value: null, isRefused: false } },
    {
      what: 'silence',
      answer: () => {
        throw new TypeError('Failed to fetch');
      },
      expected: { value: null, isRefused: false },
    },
  ])('should know whether the server did not want a new table, or only could not be asked: $what', async ({ answer, expected }) => {
    serverAnswers(answer);

    const opened: Reply<string> = await TestBed.inject(RoomApi).openRoom({
      name: 'Anna',
      isShared: true,
      isReady: false,
      preset: 'Custom',
      rules: createExampleRules({ target: 17 }),
      levels: ['Strong', 'Strong', 'Strong', 'Strong'],
      pace: null,
    });

    expect(opened).toEqual(expected);
  });

  it('should give up on a line that is dead without saying so', async () => {
    vi.spyOn(AbortSignal, 'timeout').mockReturnValue(AbortSignal.abort());
    vi.stubGlobal('fetch', (_: string, request: RequestInit) =>
      request.signal?.aborted === true ? Promise.reject(new DOMException('Timeout')) : new Promise(() => undefined),
    );

    const isDone: boolean = await TestBed.inject(RoomApi).leave('ABC234');

    expect(isDone).toBe(false);
    expect(TestBed.inject(Notices).current()).toBe('Keine Verbindung zum Server.');
  });

  it('should only ask whether a table is still there, without a word when it is not', async () => {
    serverAnswers(() => Response.json({ refusal: 'RoomNotFound' }, { status: 404 }));

    expect(await TestBed.inject(RoomApi).find('ABC234')).toBeNull();
    expect(TestBed.inject(Notices).current()).toBeNull();
  });

  it('should not take a table for gone when the server cannot answer', async () => {
    serverAnswers(() => new Response(null, { status: 502 }));

    await expect(TestBed.inject(RoomApi).find('ABC234')).rejects.toThrow('502');
  });

  it.each([
    {
      when: 'the server refuses',
      answer: () => Response.json({ refusal: 'SeatTaken' }, { status: 409 }),
      notice: 'Dieser Platz ist besetzt.',
    },
    { when: 'the server fails', answer: () => Response.json({ title: 'Error' }, { status: 500 }), notice: 'Das hat nicht geklappt.' },
    {
      when: 'nobody answers',
      answer: () => {
        throw new TypeError('Failed to fetch');
      },
      notice: 'Keine Verbindung zum Server.',
    },
  ])('should say what went wrong when $when', async ({ answer, notice }) => {
    serverAnswers(answer);

    const isDone: boolean = await TestBed.inject(RoomApi).sit('ABC234', 'Anna', 1);

    expect(isDone).toBe(false);
    expect(TestBed.inject(Notices).current()).toBe(notice);
  });
});
