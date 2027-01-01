import { TestBed } from '@angular/core/testing';
import { Notices } from '../shared/notices';
import { createExampleRules } from '../testing/example-factories';
import { RoomApi } from './room-api';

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
    expect(sent).toEqual([{ url: '/api/rooms/ABC234/me/answers', method: 'POST', body: { answer: 38, moment: 107 } }]);
  });

  it('should be ready for the rules this person sees', async () => {
    serverAnswers(() => new Response(null, { status: 204 }));

    await TestBed.inject(RoomApi).getReady('ABC234', true, createExampleRules({ target: 500 }));

    expect(sent).toEqual([
      { url: '/api/rooms/ABC234/me/ready', method: 'PUT', body: { isReady: true, rules: createExampleRules({ target: 500 }) } },
    ]);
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
