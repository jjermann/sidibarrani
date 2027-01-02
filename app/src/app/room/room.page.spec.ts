import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { page } from 'vitest/browser';
import { RoomApi } from '../api/room-api';
import { RoomScreen } from '../api/types';
import { Me } from '../shared/me';
import { EventSourceStub, stubEventSource } from '../testing/event-source.stub';
import {
  createExamplePlay,
  createExampleResult,
  createExampleRoom,
  createExampleRoomWith,
  createExampleRules,
  createExampleSeat,
  createExampleTrick,
} from '../testing/example-factories';
import { press, settle } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { RoomPage } from './room.page';

const ALONE: Partial<RoomScreen> = { isShared: false, canInvite: false };
/** Somebody who has followed a link to a table with a free seat. */
const GUEST: RoomScreen = createExampleRoomWith('Left', { canSit: true }, { isSeated: false, canSetUp: false, rulesBy: 'Beat' });

describe('RoomPage', () => {
  let streams: EventSourceStub[];
  let api: RoomApiStub;
  let me: Me;
  let visited: unknown[];

  beforeEach(async () => {
    streams = stubEventSource();
    api = createRoomApiStub();
    visited = [];
    TestBed.configureTestingModule({ providers: [api.provider, provideRouter([])] });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockImplementation((commands) => {
      visited.push(commands);

      return Promise.resolve(true);
    });
    me = TestBed.inject(Me);
    const fixture: ComponentFixture<RoomPage> = TestBed.createComponent(RoomPage);
    fixture.componentRef.setInput('code', 'ABC234');
    await fixture.whenStable();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('should say that it is about to begin until the table is there', async () => {
    await expect.element(page.getByRole('status')).toMatchTextContent('Gleich geht es los …');

    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));

    await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
    expect(page.getByText('Gleich geht es los …').elements()).toEqual([]);
  });

  it('should show the setup before a game and the table during one', async () => {
    streams[0]!.send(createExampleRoom());
    await expect.element(page.getByRole('heading', { name: 'Mit Freunden' })).toBeVisible();

    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));

    await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
  });

  it('should let the next card come at once after the own hand has put the trick away', async () => {
    const trick = createExampleTrick('Left');
    streams[0]!.send(createExampleRoom({ table: createExamplePlay({ moment: 4, isMyTurn: false, trick, isTrickFull: true }) }));

    await press(page.getByRole('button', { name: 'Stich von Heidi: wegräumen' }));
    streams[0]!.send(createExampleRoom({ table: createExamplePlay({ moment: 5, trick: trick.slice(3), lastTrick: trick }) }));

    await expect.element(page.getByRole('status'), { timeout: 500 }).toMatchTextContent('Du bist an der Reihe');
  });

  it('should lead to rules and seats after a game, and back with the next one', async () => {
    const over = createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: true }) });
    streams[0]!.send(createExampleRoom({ table: over }));

    await press(page.getByRole('button', { name: 'Regeln und Plätze ändern' }));
    await expect.element(page.getByRole('heading', { name: 'Mit Freunden' })).toBeVisible();
    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));

    await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
  });

  describe('what the browser remembers', () => {
    it.each([
      { kind: 'alone', room: createExampleRoom(ALONE), expected: ['ABC234', 'OTHER2'] },
      { kind: 'with friends', room: createExampleRoom(), expected: ['OTHER1', 'ABC234'] },
    ])('should be the table $kind, without forgetting the other one', async ({ room, expected }) => {
      me.alone.set('OTHER1');
      me.friends.set('OTHER2');

      streams[0]!.send(room);

      await expect.poll(() => [me.alone(), me.friends()]).toEqual(expected);
    });

    it('should not be a table, nor its rules, where somebody is only looking', async () => {
      me.friends.set('MINE23');

      streams[0]!.send({ ...GUEST, preset: 'Published' });
      await press(page.getByRole('button', { name: 'Zur Startseite' }));

      expect(visited).toEqual([['/']]);
      expect(api.calls).toEqual([]);
      expect(me.friends()).toBe('MINE23');
      expect(me.rules().preset).toBe('House');
    });

    it('should not be the rules of a table, also where this person has chosen them', async () => {
      const rules = createExampleRules({ target: 500 });

      streams[0]!.send(createExampleRoom({ preset: 'Custom', rules }));

      await expect.element(page.getByRole('button', { name: 'Eigene', pressed: true })).toBeVisible();
      expect(me.rules()).toEqual({ preset: 'House', rules: null });
    });
  });

  it('should keep game and seat on the way to the start page', async () => {
    streams[0]!.send(createExampleRoom({ isPlaying: true, table: createExamplePlay() }));
    await press(page.getByRole('button', { name: 'Menü' }));

    await press(page.getByRole('button', { name: 'Zur Startseite' }));

    expect(visited).toEqual([['/']]);
    expect(api.calls).toEqual([]);
    expect(me.friends()).toBe('ABC234');
  });

  describe('when somebody leaves for good', () => {
    async function play(room: Partial<RoomScreen> = {}): Promise<void> {
      streams[0]!.send(createExampleRoom({ ...room, isPlaying: true, table: createExamplePlay() }));
      await press(page.getByRole('button', { name: 'Menü' }));
    }

    it.each([
      {
        how: 'with friends',
        room: { isLastPerson: false },
        name: 'Spiel verlassen',
        question: 'Spiel verlassen? Eine KI spielt es für dich zu Ende.',
      },
      { how: 'that friends have left', room: {}, name: 'Spiel beenden', question: 'Spiel beenden? Der Stand geht verloren.' },
      { how: 'alone', room: ALONE, name: 'Spiel beenden', question: 'Spiel beenden? Der Stand geht verloren.' },
    ])('should only do so in the middle of a game $how when it is meant', async ({ room, name, question }) => {
      const asked = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);
      await play(room);

      await press(page.getByRole('button', { name }));
      const afterNo: unknown[] = [...api.calls];
      await press(page.getByRole('button', { name }));

      expect(asked.mock.calls).toEqual([[question], [question]]);
      expect(afterNo).toEqual([]);
      expect(api.calls).toEqual([['leave', 'ABC234']]);
      await expect.poll(() => visited).toEqual([['/']]);
      expect([me.alone(), me.friends()]).toEqual(['', '']);
    });

    it.each([
      { when: 'before a game', room: createExampleRoom(), name: 'Tisch verlassen' },
      {
        when: 'after one',
        room: createExampleRoom({ table: createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: false }) }) }),
        name: /^Tisch verlassen/,
      },
    ])('should not ask $when', async ({ room, name }) => {
      const question = vi.spyOn(window, 'confirm');
      streams[0]!.send(room);

      await press(page.getByRole('button', { name }));

      await expect.poll(() => visited).toEqual([['/']]);
      expect(api.calls).toEqual([['leave', 'ABC234']]);
      expect(question).not.toHaveBeenCalled();
    });

    it('should lead away although the table without this person is there before the answer', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      vi.spyOn(TestBed.inject(RoomApi), 'leave').mockImplementation(async () => {
        streams[0]!.send({ ...GUEST, isPlaying: true });
        await settle();

        return true;
      });
      await play();

      await press(page.getByRole('button', { name: 'Spiel beenden' }));

      await expect.poll(() => visited).toEqual([['/']]);
      expect(page.getByRole('heading').elements()).toEqual([]);
    });

    it('should show the table again when the seat could not be given back', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      api.refused.add('leave');
      await play();

      await press(page.getByRole('button', { name: 'Spiel beenden' }));

      await expect.element(page.getByRole('group', { name: 'Deine Karten' })).toBeVisible();
      expect(api.calls).toEqual([['leave', 'ABC234']]);
      expect(visited).toEqual([]);
      expect(me.friends()).toBe('ABC234');
    });
  });

  it.each([
    { where: 'at the table', table: createExamplePlay() },
    { where: 'before a game', table: null },
  ])('should show itself again when somebody who was given up $where says so', async ({ table }) => {
    streams[0]!.send(createExampleRoomWith('Me', { isPresent: false }, { table }));

    await press(page.getByRole('button', { name: 'Ich bin wieder da' }));

    expect(streams.length).toBe(2);
  });

  it('should have somebody wait who comes during a game', async () => {
    streams[0]!.send({ ...createExampleRoom({ isSeated: false, isPlaying: true }), seats: [createExampleSeat()] });

    await expect.element(page.getByRole('heading', { name: 'Spiel läuft' })).toBeVisible();
  });

  it('should only say so when there is no seat left for somebody', async () => {
    const seats = (['Me', 'Right', 'Partner', 'Left'] as const).map((place, seat) => createExampleSeat({ seat, place, isFree: false }));

    streams[0]!.send({ ...GUEST, seats });
    await expect.element(page.getByText('An diesem Tisch ist kein Platz frei.')).toBeVisible();
    await press(page.getByRole('button', { name: 'Zur Startseite' }));

    expect(visited).toEqual([['/']]);
    expect(page.getByRole('article').elements()).toEqual([]);
  });

  it('should no longer look for a table that is gone', async () => {
    vi.stubGlobal('fetch', () => Promise.resolve(new Response(null, { status: 404 })));
    streams[0]!.send(createExampleRoom());

    streams[0]!.fail();

    await expect.element(page.getByText('Diesen Tisch gibt es nicht mehr.'), { timeout: 3000 }).toBeVisible();
    expect(page.getByRole('alert').elements()).toEqual([]);
  });

  it('should say that the line is broken above whatever is open, and let no touch through to the cards', async () => {
    vi.stubGlobal('fetch', () => new Promise(() => undefined));
    streams[0]!.send(createExampleRoom({ table: createExamplePlay() }));
    await press(page.getByRole('button', { name: 'Menü' }));

    streams[0]!.fail();
    await expect.element(page.getByRole('alert')).toBeVisible();

    const box: DOMRect = page.getByRole('alert').element().getBoundingClientRect();
    expect(document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2)).toBe(page.getByRole('alert').element());
  });

  it('should say when the line is broken, also when there never was one', async () => {
    // Nobody answers whether the table is still there.
    vi.stubGlobal('fetch', () => new Promise(() => undefined));
    streams[0]!.fail();
    await expect.element(page.getByRole('alert')).toMatchTextContent('Verbindung wird wiederhergestellt');
    expect(page.getByText('Gleich geht es los …').elements()).toEqual([]);

    streams[0]!.send(createExampleRoom());
    await expect.poll(() => page.getByRole('alert').elements()).toEqual([]);
    streams[0]!.fail();

    await expect.element(page.getByRole('alert')).toMatchTextContent('Verbindung wird wiederhergestellt');
  });
});
