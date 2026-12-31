import { TestBed } from '@angular/core/testing';
import { Notices } from '../shared/notices';
import { RoomApi } from './room-api';

describe('RoomApi', () => {
  let sent: { url: string; method: string | undefined; body: unknown }[];

  function serverAnswers(answer: () => Response): void {
    vi.stubGlobal('fetch', (url: string, request: RequestInit) => {
      sent.push({ url, method: request.method, body: request.body === null ? null : JSON.parse(request.body as string) });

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
  });

  it('should send an answer with the moment it is meant for', async () => {
    serverAnswers(() => new Response(null, { status: 204 }));

    const isDone: boolean = await TestBed.inject(RoomApi).answer('ABC234', 38, 107);

    expect(isDone).toBe(true);
    expect(sent).toEqual([{ url: '/api/rooms/ABC234/me/answers', method: 'POST', body: { answer: 38, moment: 107 } }]);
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
