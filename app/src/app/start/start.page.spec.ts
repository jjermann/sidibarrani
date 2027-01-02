import { signal, WritableSignal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { page, userEvent } from 'vitest/browser';
import { Line, News } from '../api/line';
import { Reply, RoomApi } from '../api/room-api';
import { OpenRoomRequest, RoomScreen, RoomSummary } from '../api/types';
import { Me, Preferences } from '../shared/me';
import { Notices } from '../shared/notices';
import { EventSourceStub, stubEventSource } from '../testing/event-source.stub';
import {
  createExamplePace,
  createExamplePlay,
  createExampleRoom,
  createExampleRoomWith,
  createExampleRules,
} from '../testing/example-factories';
import { press, settle } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { StartPage } from './start.page';

const ALONE: RoomScreen = createExampleRoom({
  code: 'ALONE2',
  isShared: false,
  isPlaying: true,
  table: createExamplePlay({ score: { us: 65, them: 90 } }),
});
const FRIENDS: RoomScreen = createExampleRoomWith('Left', { isFree: false, name: 'Beat' }, { code: 'FRIEND', isPlaying: true });
const WITH_BEAT: RoomSummary = { code: 'FRIEND', names: ['Anna', 'Beat'], freeSeats: 2, isPlaying: true };

describe('StartPage', () => {
  let fixture: ComponentFixture<StartPage>;
  let api: RoomApiStub;
  let me: Me;
  let streams: EventSourceStub[];
  let visited: unknown[];
  let news: WritableSignal<News | null>;

  /** Somebody comes with this browser, and with what it remembers. */
  function arrive(): void {
    streams = stubEventSource();
    visited = [];
    api = createRoomApiStub([ALONE, FRIENDS]);
    news = signal<News | null>(null);
    TestBed.configureTestingModule({
      providers: [api.provider, provideRouter([]), { provide: Line, useFactory: () => Object.assign(new Line(), { news }) }],
    });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockImplementation((commands) => {
      visited.push(commands);

      return Promise.resolve(true);
    });
    me = TestBed.inject(Me);
  }

  /** The start page of somebody whose browser remembers what has been noted in `me` before. */
  async function open(): Promise<void> {
    fixture = TestBed.createComponent(StartPage);
    await fixture.whenStable();
  }

  /** The server is there, and knows these open tables. */
  async function connect(tables: RoomSummary[] = []): Promise<void> {
    streams.at(-1)!.send(tables);
    await settle();
  }

  /** What is wanted most, on the page one sees: the start page, or one that lies over it. */
  function yellow(): string[] {
    const seen: ParentNode = document.querySelector(':popover-open') ?? document;

    return [...seen.querySelectorAll('.primary')]
      .filter((button: Element) => button.checkVisibility())
      .map((button: Element) => button.firstChild?.textContent?.trim() ?? '');
  }

  beforeEach(() => {
    arrive();
  });

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('should deal at once when somebody plays alone, without asking for a name', async () => {
    await open();

    await press(page.getByRole('button', { name: /Allein spielen\s*Hausregeln, KI stark/ }));

    expect(api.calls).toEqual([
      [
        'openRoom',
        {
          name: '',
          isShared: false,
          isReady: true,
          preset: 'House',
          rules: null,
          levels: ['Strong', 'Strong', 'Strong', 'Strong'],
          pace: null,
        },
      ],
    ]);
    expect(visited).toEqual([['/tisch', 'NEW234']]);
  });

  it('should begin alone with what the settings say', async () => {
    const rules = createExampleRules({ target: 500 });
    me.rules.set({ preset: 'Custom', rules });
    me.levels.set(['Strong', 'Good', 'Good', 'Good']);
    me.pace.set(createExamplePace({ speed: 'Slow', countAlong: true }));
    await open();

    await press(page.getByRole('button', { name: /Eigene Regeln, KI gut/ }));

    expect(api.calls).toEqual([
      [
        'openRoom',
        {
          name: '',
          isShared: false,
          isReady: true,
          preset: 'Custom',
          rules,
          levels: ['Strong', 'Good', 'Good', 'Good'],
          pace: createExamplePace({ speed: 'Slow', countAlong: true }),
        },
      ],
    ]);
  });

  it('should not send own rules along with a preset, whatever they are', async () => {
    me.rules.set({ preset: 'Published', rules: createExampleRules({ target: 500 }) });
    await open();

    await press(page.getByRole('button', { name: /Offizielle Regeln, KI stark/ }));

    expect(api.calls).toEqual([['openRoom', expect.objectContaining({ preset: 'Published', rules: null })]]);
  });

  describe('when the server does not open a table with what somebody has chosen', () => {
    const USUAL: Preferences = { preset: 'House', rules: null, levels: ['Strong', 'Strong', 'Strong', 'Strong'], pace: null };

    const chosen = (): Preferences => ({ ...me.rules(), levels: me.levels(), pace: me.pace() });

    /** A server that answers like this to the first wish, and like that to the next one. */
    async function play(first: Reply<string>, next: Reply<string>): Promise<OpenRoomRequest[]> {
      const wishes: OpenRoomRequest[] = [];
      vi.spyOn(TestBed.inject(RoomApi), 'openRoom').mockImplementation(async (wish) => {
        wishes.push(wish);

        return wishes.length === 1 ? first : next;
      });
      await open();
      await press(page.getByRole('button', { name: /Allein spielen/ }));
      await expect.element(page.getByRole('button', { name: /Allein spielen/ })).toBeEnabled();

      return wishes;
    }

    it.each<{ what: string; choice: Partial<Preferences> }>([
      { what: 'own rules', choice: { preset: 'Custom', rules: createExampleRules({ target: 17 }) } },
      { what: 'a preset', choice: { preset: 'Published' } },
      { what: 'a strength of the AIs', choice: { levels: ['Good', 'Good'] } },
      { what: 'a pace', choice: { pace: createExamplePace({ speed: 'Slow' }) } },
    ])('should open it with the usual, say so, and forget what is no longer possible: $what', async ({ choice }) => {
      me.choose({ ...USUAL, ...choice });

      const wishes: OpenRoomRequest[] = await play({ value: null, isRefused: true }, { value: 'NEW234', isRefused: false });

      expect(wishes.length).toBe(2);
      expect(wishes[1]).toEqual({ name: '', isShared: false, isReady: true, ...USUAL });
      expect(visited).toEqual([['/tisch', 'NEW234']]);
      expect(TestBed.inject(Notices).current()).toBe('Deine Einstellungen gehen so nicht mehr. Es gelten die Hausregeln mit starker KI.');
      expect(chosen()).toEqual(USUAL);
    });

    it.each([
      { why: 'only the line is broken', isRefused: false, wishes: 1 },
      { why: 'the server has another reason', isRefused: true, wishes: 2 },
    ])('should keep it when $why', async ({ isRefused, wishes }) => {
      const choice: Preferences = { ...USUAL, preset: 'Custom', rules: createExampleRules({ target: 500 }) };
      me.choose(choice);

      const sent: OpenRoomRequest[] = await play({ value: null, isRefused }, { value: null, isRefused });

      expect(sent.length).toBe(wishes);
      expect(visited).toEqual([]);
      expect(TestBed.inject(Notices).current()).toBeNull();
      expect(chosen()).toEqual(choice);
    });
  });

  it.each([
    { key: 'sidibarrani.name', left: '{"first":"Anna"}' },
    { key: 'sidibarrani.rules', left: '"House"' },
    { key: 'sidibarrani.rules', left: '{"preset":"Tournament","rules":null}' },
    { key: 'sidibarrani.levels', left: '{"ai":"Strong"}' },
    { key: 'sidibarrani.levels', left: '["Genius","Genius","Genius","Genius"]' },
    { key: 'sidibarrani.decks', left: '"french-jass"' },
    { key: 'sidibarrani.decks', left: '[{"key":"tarot","name":"Tarot","suits":"Tarot"}]' },
  ])('should begin as usual when an older version has left $left as $key', async ({ key, left }) => {
    localStorage.setItem(key, left);
    TestBed.resetTestingModule();
    arrive();
    // Nothing takes the place of what is remembered before the page is there.
    vi.spyOn(TestBed.inject(RoomApi), 'decks').mockReturnValue(new Promise(() => undefined));

    await open();
    await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));

    await expect.element(page.getByRole('button', { name: /Allein spielen\s*Hausregeln, KI stark/ })).toBeVisible();
    await expect.element(page.getByLabelText('Dein Name')).toHaveValue('');
  });

  it('should say so when the AIs are of different strength', async () => {
    me.rules.set({ preset: 'Published', rules: null });
    me.levels.set(['Strong', 'Strong', 'Beginner', 'Strong']);

    await open();

    await expect.element(page.getByRole('button', { name: /Allein spielen/ })).toMatchTextContent('Offizielle Regeln, KI verschieden');
  });

  it('should lead to the settings, and not ask which rules there are before somebody is there', async () => {
    const asked = vi.spyOn(TestBed.inject(RoomApi), 'rules');
    await open();

    await press(page.getByRole('button', { name: 'Einstellungen' }));

    expect(visited).toEqual([['/einstellungen']]);
    expect(asked).not.toHaveBeenCalled();
  });

  it.each(['So geht es', 'Über'])('should have a page for "%s", with the way back', async (name) => {
    await open();

    await press(page.getByRole('button', { name }));
    await expect.element(page.getByRole('dialog', { name }).getByRole('heading', { name })).toBeVisible();
    await press(page.getByRole('button', { name: 'Zurück' }));

    await expect.element(page.getByRole('button', { name })).toHaveFocus();
    expect(page.getByRole('dialog').elements()).toEqual([]);
  });

  it('should come back from such a page with the keys that lead out of it: what lies below it cannot be seen', async () => {
    await open();
    await press(page.getByRole('button', { name: 'So geht es' }));
    await expect.element(page.getByRole('button', { name: 'Zurück' })).toHaveFocus();

    await userEvent.tab();

    await expect.element(page.getByRole('button', { name: 'So geht es' })).toHaveFocus();
    expect(page.getByRole('dialog').elements()).toEqual([]);
  });

  it('should ask for the name only when friends will read it, and then open the table', async () => {
    await open();
    await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toMatchTextContent('Tisch öffnen und einladen');
    await expect.element(page.getByLabelText('Dein Name')).not.toBeVisible();

    await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));
    await expect.element(page.getByLabelText('Dein Name')).toHaveFocus();
    await expect.element(page.getByRole('alert')).toMatchTextContent('Wie heisst du?');
    const whileAsked: string[] = yellow();
    await userEvent.type(page.getByLabelText('Dein Name'), 'Anna{Enter}');

    await expect.poll(() => visited).toEqual([['/tisch', 'NEW234']]);
    expect(whileAsked).toEqual(['Tisch öffnen']);
    expect(api.calls).toEqual([['openRoom', expect.objectContaining({ name: 'Anna', isShared: true, isReady: false })]]);
  });

  it('should open a table for friends at once under a name it knows', async () => {
    me.name.set('Anna');
    await open();

    await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));

    expect(api.calls).toEqual([['openRoom', expect.objectContaining({ name: 'Anna', isShared: true })]]);
  });

  it('should lead back to the start page from the question for the name, and ask it again', async () => {
    await open();

    await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));
    await press(page.getByRole('button', { name: 'Zurück' }));
    await expect.element(page.getByLabelText('Dein Name')).not.toBeVisible();
    await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));

    await expect.element(page.getByLabelText('Dein Name')).toHaveFocus();
    expect(api.calls).toEqual([]);
  });

  describe('when tables are remembered', () => {
    beforeEach(() => {
      me.name.set('Anna');
      me.alone.set('ALONE2');
      me.friends.set('FRIEND');
    });

    it('should lead back to both, with how it stands and who is there', async () => {
      await open();
      await connect();

      await press(page.getByRole('button', { name: /Allein weiterspielen\s*Wir 65, Gegner 90/ }));
      await press(page.getByRole('button', { name: /Mit Freunden weiterspielen\s*Beat/ }));

      expect(visited).toEqual([
        ['/tisch', 'ALONE2'],
        ['/tisch', 'FRIEND'],
      ]);
      expect(api.calls).toEqual([]);
      expect(yellow()).toEqual(['Mit Freunden weiterspielen']);
    });

    it('should have its rows at their place before the server has said what became of the tables', async () => {
      const tops = (): number[] =>
        ['Neues Spiel', 'Neuer Tisch', 'Code eingeben', 'Einstellungen'].map(
          (name) => page.getByRole('button', { name }).element().getBoundingClientRect().top,
        );
      await open();
      const before: number[] = tops();
      await expect.element(page.getByRole('button', { name: 'Neuer Tisch' })).toBeDisabled();

      await connect();

      await expect.element(page.getByRole('button', { name: 'Neues Spiel' })).toBeEnabled();
      await expect.element(page.getByRole('button', { name: 'Neuer Tisch' })).toBeEnabled();
      expect(tops()).toEqual(before);
    });

    it('should lead back to a table where nobody else has come yet', async () => {
      vi.spyOn(TestBed.inject(RoomApi), 'find').mockResolvedValue(createExampleRoom({ code: 'FRIEND' }));
      await open();

      await connect();

      await expect.element(page.getByRole('button', { name: /Mit Freunden/ })).toMatchTextContent('Dein Tisch ist noch offen');
    });

    it.each<{ why: string; rooms: RoomScreen[] }>([
      { why: 'they are gone', rooms: [] },
      { why: 'their seats are free again', rooms: [ALONE, FRIENDS].map((room) => ({ ...room, isSeated: false })) },
      { why: 'the game alone is over', rooms: [{ ...ALONE, isPlaying: false }] },
    ])('should forget them when $why', async ({ rooms }) => {
      vi.spyOn(TestBed.inject(RoomApi), 'find').mockImplementation(async (code) => rooms.find((room) => room.code === code) ?? null);
      await open();

      await connect();

      await expect.element(page.getByRole('button', { name: /Allein spielen/ })).toHaveClass('primary');
      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toBeVisible();
      expect([me.alone(), me.friends()]).toEqual(['', '']);
    });

    it('should only give up the running game for a new one when that is meant', async () => {
      const question = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);
      await open();
      await connect();

      await press(page.getByRole('button', { name: 'Neues Spiel' }));
      const afterNo: unknown[] = [...api.calls];
      await press(page.getByRole('button', { name: 'Neues Spiel' }));

      expect(question.mock.calls).toEqual([['Spiel beenden? Der Stand geht verloren.'], ['Spiel beenden? Der Stand geht verloren.']]);
      expect(afterNo).toEqual([]);
      expect(api.calls).toEqual([
        ['leave', 'ALONE2'],
        ['openRoom', expect.objectContaining({ isShared: false, isReady: true })],
      ]);
      expect(visited).toEqual([['/tisch', 'NEW234']]);
    });

    it('should leave the friends before another table is opened', async () => {
      const question = vi.spyOn(window, 'confirm').mockReturnValue(true);
      await open();
      await connect();

      await press(page.getByRole('button', { name: 'Neuer Tisch' }));

      expect(question.mock.calls).toEqual([['Spiel verlassen? Eine KI spielt für dich weiter.']]);
      expect(api.calls).toEqual([
        ['leave', 'FRIEND'],
        ['openRoom', expect.objectContaining({ isShared: true, isReady: false })],
      ]);
    });

    it('should see who has come meanwhile whenever the server says something', async () => {
      const find = vi.spyOn(TestBed.inject(RoomApi), 'find');
      me.alone.set('');
      find.mockResolvedValue(createExampleRoom({ code: 'FRIEND' }));
      await open();
      await connect();
      await expect.element(page.getByRole('button', { name: /Mit Freunden/ })).toMatchTextContent('Dein Tisch ist noch offen');

      find.mockResolvedValue(FRIENDS);
      await connect();

      await expect.element(page.getByRole('button', { name: /Mit Freunden/ })).toMatchTextContent('Beat');
    });

    it('should open another table at once where the own seat is already gone', async () => {
      const question = vi.spyOn(window, 'confirm');
      const find = vi.spyOn(TestBed.inject(RoomApi), 'find');
      await open();
      await connect();
      await expect.element(page.getByRole('button', { name: 'Neuer Tisch' })).toBeVisible();

      find.mockResolvedValue({ ...FRIENDS, isSeated: false });
      await press(page.getByRole('button', { name: 'Neuer Tisch' }));

      await expect.poll(() => visited).toEqual([['/tisch', 'NEW234']]);
      expect(api.calls).toEqual([['openRoom', expect.objectContaining({ isShared: true })]]);
      expect(question).not.toHaveBeenCalled();
    });

    it('should ask about the game that has begun meanwhile', async () => {
      const question = vi.spyOn(window, 'confirm').mockReturnValue(false);
      const find = vi.spyOn(TestBed.inject(RoomApi), 'find');
      find.mockResolvedValue({ ...FRIENDS, isPlaying: false });
      await open();
      await connect();
      await expect.element(page.getByRole('button', { name: 'Neuer Tisch' })).toBeVisible();

      find.mockResolvedValue(FRIENDS);
      await press(page.getByRole('button', { name: 'Neuer Tisch' }));

      await expect.poll(() => question.mock.calls.length).toBe(1);
      expect(api.calls).toEqual([]);
    });

    it('should no longer know the table that was left, also when no other one could be opened', async () => {
      vi.spyOn(window, 'confirm').mockReturnValue(true);
      vi.spyOn(TestBed.inject(RoomApi), 'openRoom').mockResolvedValue({ value: null, isRefused: false });
      await open();
      await connect();

      await press(page.getByRole('button', { name: 'Neuer Tisch' }));

      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toBeVisible();
      expect(page.getByRole('button', { name: 'Neuer Tisch' }).elements()).toEqual([]);
      expect(visited).toEqual([]);
    });

    it('should not take them for gone when nobody could be asked', async () => {
      const find = vi.spyOn(TestBed.inject(RoomApi), 'find').mockRejectedValueOnce(new TypeError('Failed to fetch'));
      await open();
      await connect();
      const afterTheFailure: string = me.alone();

      streams[0]!.fail();
      await connect();

      await expect.element(page.getByRole('button', { name: /Allein weiterspielen/ })).toMatchTextContent('Wir 65, Gegner 90');
      expect(afterTheFailure).toBe('ALONE2');
      expect(find).toHaveBeenCalledWith('ALONE2');
    });

    it('should not list the own table among those one could join', async () => {
      await open();

      await connect([WITH_BEAT, { ...WITH_BEAT, code: 'OTHER2', names: ['Dora'] }]);

      await expect.element(page.getByRole('button', { name: /Dora\s*Spiel läuft, 2 frei/ })).toBeVisible();
      expect(page.getByRole('button', { name: /Anna, Beat/ }).elements()).toEqual([]);
    });
  });

  describe('when the server cannot be reached', () => {
    it('should only say so, hide what it does not know, and try again with a touch', async () => {
      await open();
      await connect([WITH_BEAT]);
      await expect.element(page.getByRole('heading', { name: 'Offene Tische' })).toBeVisible();

      streams[0]!.fail();
      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toMatchTextContent('Keine Verbindung');
      const whileCutOff: Element[] = page.getByRole('heading', { name: 'Offene Tische' }).elements();
      await expect.element(page.getByText('Code eingeben').first()).not.toBeVisible();
      await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));

      expect(whileCutOff).toEqual([]);
      expect(streams.length).toBe(2);
      expect(api.calls).toEqual([]);
      await connect([WITH_BEAT]);
      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toMatchTextContent('Tisch öffnen und einladen');
    });

    it('should try to open the table for somebody who is just typing the name, and not do nothing', async () => {
      await open();
      await connect();
      await press(page.getByRole('button', { name: /Mit Freunden spielen/ }));

      streams[0]!.fail();
      await expect.element(page.getByText('Keine Verbindung').first()).toBeInTheDocument();
      await userEvent.type(page.getByLabelText('Dein Name'), 'Anna{Enter}');

      await expect.poll(() => api.calls).toEqual([['openRoom', expect.objectContaining({ name: 'Anna', isShared: true })]]);
    });

    it('should leave a code in sight that somebody is just typing', async () => {
      await open();
      await connect();
      await press(page.getByRole('button', { name: 'Code eingeben' }));
      await userEvent.fill(page.getByLabelText('Code vom Tisch'), 'ABC');

      streams[0]!.fail();
      await expect.element(page.getByText('Code eingeben').first()).not.toBeVisible();

      await expect.element(page.getByLabelText('Code vom Tisch')).toBeVisible();
      await expect.element(page.getByLabelText('Code vom Tisch')).toHaveValue('ABC');
    });

    it('should not move anything on the page', async () => {
      const top = (): number => page.getByRole('button', { name: 'Einstellungen' }).element().getBoundingClientRect().top;
      await open();
      await connect();
      const before: number = top();

      streams[0]!.fail();
      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen/ })).toMatchTextContent('Keine Verbindung');

      expect(top()).toBe(before);
    });
  });

  it('should list the tables that are open, and nothing when there are none', async () => {
    await open();
    await connect();
    const without: Element[] = page.getByRole('heading', { name: 'Offene Tische' }).elements();

    await connect([{ code: 'DEF567', names: ['Beat', 'Carla'], freeSeats: 2, isPlaying: false }]);
    await press(page.getByRole('button', { name: /Beat, Carla\s*2 frei/ }));

    expect(without).toEqual([]);
    expect(visited).toEqual([['/tisch', 'DEF567']]);
  });

  describe('when there is something to tell', () => {
    it('should say it in the place of the claim, so that nothing moves', async () => {
      const top = (): number =>
        page
          .getByRole('button', { name: /Allein spielen/ })
          .element()
          .getBoundingClientRect().top;
      await open();
      await expect.element(page.getByText('Bieten, stechen, Sidi sagen.')).toBeVisible();
      const before: number = top();

      news.set({ text: 'Neue Version bereit', button: { text: 'Aktualisieren', press: () => undefined } });

      await expect.element(page.getByText(/Neue Version bereit/)).toBeVisible();
      expect(top()).toBe(before);
      expect(yellow()).toEqual(['Allein spielen']);
    });

    it('should do something about it with a touch', async () => {
      const touched = vi.fn();
      await open();

      news.set({ text: 'Neue Version bereit', button: { text: 'Aktualisieren', press: touched } });
      await press(page.getByRole('button', { name: 'Aktualisieren' }));

      expect(touched).toHaveBeenCalledTimes(1);
    });
  });

  describe('when nobody else can come', () => {
    beforeEach(() => {
      Object.assign(TestBed.inject(Line), { canShare: false });
    });

    it('should show that friends are not possible here, and offer and ask nothing that has to do with them', async () => {
      await open();

      await expect.element(page.getByRole('button', { name: /Mit Freunden spielen\s*Geht in dieser Version noch nicht/ })).toBeDisabled();
      expect(page.getByText('Code eingeben').elements()).toEqual([]);
      expect(page.getByLabelText('Dein Name').elements()).toEqual([]);
      expect(page.getByText(/Dein Name/).elements()).toEqual([]);
      expect(streams).toEqual([]);
    });

    it('should lead back to the game alone', async () => {
      me.alone.set('ALONE2');
      await open();

      await press(page.getByRole('button', { name: /Allein weiterspielen\s*Wir 65, Gegner 90/ }));

      expect(visited).toEqual([['/tisch', 'ALONE2']]);
    });

    it('should say that it is about to begin as long as the tables have not started', async () => {
      vi.spyOn(TestBed.inject(RoomApi), 'openRoom').mockReturnValue(new Promise(() => undefined));
      await open();

      await press(page.getByRole('button', { name: /Allein spielen/ }));

      await expect.element(page.getByRole('button', { name: /Allein spielen\s*Gleich geht es los …/ })).toBeDisabled();
    });
  });

  it('should lead to the table whose code was typed', async () => {
    await open();

    await press(page.getByRole('button', { name: 'Code eingeben' }));
    await expect.element(page.getByLabelText('Code vom Tisch')).toHaveFocus();
    await userEvent.fill(page.getByLabelText('Code vom Tisch'), 'friend');

    await expect.poll(() => visited).toEqual([['/tisch', 'FRIEND']]);
  });
});
