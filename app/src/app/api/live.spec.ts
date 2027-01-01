import { signal, WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { EventSourceStub, stubEventSource } from '../testing/event-source.stub';
import { live, Live } from './live';

const ADDRESS: string = '/api/rooms/ABC234/stream';

describe('live', () => {
  let streams: EventSourceStub[];
  let address: WritableSignal<string | null>;
  let room: Live<number>;

  /** What the server says when the app asks whether the room is still there. */
  function serverAnswers(status: number): void {
    vi.stubGlobal('fetch', () => Promise.resolve(new Response(null, { status })));
  }

  beforeEach(() => {
    vi.useFakeTimers();
    streams = stubEventSource();
    address = signal<string | null>(ADDRESS);
    room = TestBed.runInInjectionContext(() => live<number>(address));
    TestBed.tick();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should show the newest value', () => {
    streams[0]!.send(1);
    streams[0]!.send(2);

    expect(streams.map((stream) => stream.url)).toEqual([ADDRESS]);
    expect(room.value()).toBe(2);
    expect(room.isConnected()).toBe(true);
  });

  it('should keep the last value and open the stream again when the server ended it', async () => {
    serverAnswers(200);
    streams[0]!.send(1);

    streams[0]!.fail();
    const whileAway: boolean | null = room.isConnected();
    await vi.advanceTimersByTimeAsync(0);

    expect(whileAway).toBe(false);
    expect(room.value()).toBe(1);
    expect(streams.length).toBe(2);
  });

  it('should only doubt the line at first, and say that it is broken as long as no try succeeds', async () => {
    serverAnswers(502);
    const atFirst: boolean | null = room.isConnected();

    streams[0]!.fail();
    await vi.advanceTimersByTimeAsync(0);
    const whileTrying: boolean | null = room.isConnected();
    room.reopen();

    expect([atFirst, whileTrying, room.isConnected()]).toEqual([null, false, null]);
    expect(streams.length).toBe(3);
  });

  it('should say so at once when the server does not know the address', async () => {
    serverAnswers(404);

    streams[0]!.fail();
    await vi.advanceTimersByTimeAsync(0);

    expect(room.isGone()).toBe(true);
    expect(streams.length).toBe(1);
  });

  it('should try again after a while, not without end, as long as the server is silent', async () => {
    serverAnswers(502);
    streams[0]!.fail();
    await vi.advanceTimersByTimeAsync(0);
    const atOnce: number = streams.length;

    streams[1]!.fail();
    await vi.advanceTimersByTimeAsync(1499);
    const shortlyAfter: number = streams.length;
    await vi.advanceTimersByTimeAsync(1);

    expect([atOnce, shortlyAfter, streams.length]).toEqual([2, 2, 3]);
  });

  it('should open the stream again after a long silence', () => {
    streams[0]!.send(1);

    vi.advanceTimersByTime(45_000);

    expect(streams.length).toBe(2);
    expect(streams[0]!.readyState).toBe(EventSourceStub.CLOSED);
  });

  it('should also try again when a new stream never says anything', () => {
    vi.advanceTimersByTime(90_000);

    expect(streams.length).toBe(3);
  });

  it.each([
    { when: 'the phone wakes up', happen: () => document.dispatchEvent(new Event('visibilitychange')) },
    { when: 'the line is gone', happen: () => window.dispatchEvent(new Event('offline')) },
    { when: 'the line is back', happen: () => window.dispatchEvent(new Event('online')) },
    {
      when: 'somebody wants it',
      happen: () => {
        room.reopen();
      },
    },
  ])('should open the stream again when $when', ({ happen }) => {
    streams[0]!.send(1);

    happen();

    expect(streams.map((stream) => stream.readyState)).toEqual([EventSourceStub.CLOSED, 1]);
    expect(room.isConnected()).toBeNull();
    expect(room.value()).toBe(1);
  });

  it('should not open a stream again for a page that was left in the meantime', async () => {
    serverAnswers(200);
    streams[0]!.fail();
    vi.advanceTimersByTime(1500);

    TestBed.resetTestingModule();
    await vi.advanceTimersByTimeAsync(0);

    expect(streams.length).toBe(1);
  });
});
