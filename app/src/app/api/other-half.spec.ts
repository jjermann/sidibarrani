import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Obstacle, OtherHalf, wayTo } from './other-half';

/** Behind a "#", or the spec itself would be left. */
const START: string = '#over/';
const SIGN: string = '../api/rooms';

describe('wayTo', () => {
  /** What the next question brings, and every address that was asked. */
  let answer: () => Promise<Response>;
  let asked: string[];

  const there = (): Promise<Response> => Promise.resolve(Response.json([]));
  const broken = (): Promise<Response> => Promise.reject(new TypeError('Failed to fetch'));
  const look = (remembered: Obstacle | '' = ''): OtherHalf => TestBed.runInInjectionContext(() => wayTo(START, SIGN, signal(remembered)));
  const comeBack = (): boolean => document.dispatchEvent(new Event('visibilitychange'));

  beforeEach(() => {
    answer = there;
    asked = [];
    vi.stubGlobal('fetch', (address: string) => {
      asked.push(address);

      return answer();
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    location.hash = '';
  });

  it.each<{ where: string; found: () => Promise<Response>; obstacle: Obstacle | '' }>([
    { where: 'somebody answers', found: there, obstacle: '' },
    {
      where: 'there is nothing at this address, as on GitHub Pages',
      found: () => Promise.resolve(new Response('', { status: 404 })),
      obstacle: 'NotHere',
    },
    { where: 'nobody can be reached', found: broken, obstacle: 'NoConnection' },
    {
      where: 'only Caddy answers, because our server is just starting',
      found: () => Promise.resolve(new Response('', { status: 502 })),
      obstacle: 'NoConnection',
    },
  ])('should ask at once what is in the way where $where', async ({ found, obstacle }) => {
    answer = found;

    const way: OtherHalf = look(obstacle === '' ? 'NotHere' : '');

    await expect.poll(way.obstacle).toBe(obstacle);
    expect(asked).toEqual([SIGN]);
  });

  it('should go there with the wish', async () => {
    void look().go('code');

    await expect.poll(() => location.hash).toBe('#over/?code');
  });

  it('should stay where nobody answers any more, and say so', async () => {
    const way: OtherHalf = look();
    await expect.poll(() => asked.length).toBe(1);

    answer = broken;
    await way.go('play');

    expect(way.obstacle()).toBe('NoConnection');
    expect(location.hash).toBe('');
  });

  it('should stay when the question of this very tap has failed, whatever a later one has found', async () => {
    const way: OtherHalf = look();
    await expect.poll(() => asked.length).toBe(1);
    let giveUp: () => void = () => undefined;
    answer = () =>
      new Promise((_, reject) => {
        giveUp = () => {
          reject(new DOMException('Timeout'));
        };
      });
    const tap: Promise<void> = way.go('play');
    await expect.poll(() => asked.length).toBe(2);

    answer = there;
    comeBack();
    await expect.poll(() => asked.length).toBe(3);
    giveUp();
    await tap;

    expect(way.obstacle()).toBe('');
    expect(location.hash).toBe('');
  });

  it('should not call anybody back who has gone elsewhere meanwhile', async () => {
    const way: OtherHalf = look();

    const tap: Promise<void> = way.go('play');
    TestBed.resetTestingModule();
    await tap;

    expect(asked.length).toBe(2);
    expect(location.hash).toBe('');
  });

  it('should go there without asking anybody where that half is stored on this device', async () => {
    const store: Cache = await caches.open('wayTo');
    await store.put(SIGN, new Response('the start page'));
    onTestFinished(async () => {
      await caches.delete('wayTo');
    });
    answer = broken;

    void look().go('play');

    await expect.poll(() => location.hash).toBe('#over/?play');
    expect(asked).toEqual([]);
  });

  it.each([
    { when: 'the line is back', happen: () => window.dispatchEvent(new Event('online')) },
    { when: 'the page is', happen: comeBack },
    { when: 'somebody wants to go there all the same', happen: null },
  ])('should ask again when $when', async ({ happen }) => {
    answer = broken;
    const way: OtherHalf = look();
    await expect.poll(way.obstacle).toBe('NoConnection');

    answer = there;
    void (happen === null ? way.go('play') : happen());

    await expect.poll(way.obstacle).toBe('');
  });

  it('should believe the newest answer, also when an older question only gives up after it', async () => {
    let giveUp: () => void = () => undefined;
    answer = () =>
      new Promise((_, reject) => {
        giveUp = () => {
          reject(new DOMException('Timeout'));
        };
      });
    const way: OtherHalf = look('NoConnection');
    await expect.poll(() => asked.length).toBe(1);
    answer = there;
    comeBack();
    await expect.poll(way.obstacle).toBe('');

    giveUp();
    await new Promise((resolve) => setTimeout(resolve));

    expect(way.obstacle()).toBe('');
  });
});
