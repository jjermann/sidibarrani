import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page, userEvent } from 'vitest/browser';
import { Title } from '@angular/platform-browser';
import { Bid, ContractScreen, CountScreen, RoomScreen, SeatScreen, TableScreen, UsAndThem } from '../api/types';
import { Sounds } from '../shared/sounds';
import {
  createExampleBid,
  createExampleContract,
  createExampleCount,
  createExamplePace,
  createExamplePlay,
  createExampleResult,
  createExampleRoom,
  createExampleRoomWith,
  createExampleRules,
  createExampleTable,
  createExampleTrick,
} from '../testing/example-factories';
import { isWithin, lowerScreen, overlapping, press, reachableWidth, useScreen, useWideFont } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { GameTableComponent } from './game-table.component';

const TRICK_OF_HEIDI: TableScreen = createExamplePlay({ moment: 5, trick: createExampleTrick('Left'), isTrickFull: true, isMyTurn: false });

describe('GameTableComponent', () => {
  let fixture: ComponentFixture<GameTableComponent>;
  let api: RoomApiStub;

  async function show(table: TableScreen, room: RoomScreen = createExampleRoom()): Promise<void> {
    fixture.componentRef.setInput('room', { ...room, table });
    fixture.componentRef.setInput('table', table);
    await fixture.whenStable();
  }

  // The points in the panel below are a status of their own.
  function prompt(): Locator {
    return page.getByRole('status').first();
  }

  function trick(): HTMLElement {
    return (fixture.nativeElement as HTMLElement).querySelector('main > app-trick')!;
  }

  /** What stands large in the middle for a moment, or nothing. */
  function announced(): string {
    return (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('app-announcement')?.innerText ?? '';
  }

  function opacityOfTheBidAtTheTable(): string {
    return getComputedStyle(page.getByRole('main').getByRole('img', { name: '90 Ecke' }).element().parentElement!).opacity;
  }

  beforeEach(() => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
    fixture = TestBed.createComponent(GameTableComponent);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('should put a full trick away, name its winner and tell the server which one', async () => {
    let cleared: number = 0;
    fixture.componentInstance.cleared.subscribe(() => cleared++);
    await show(TRICK_OF_HEIDI);

    await press(page.getByRole('button', { name: 'Stich von Heidi: wegräumen' }));

    expect(cleared).toBe(1);
    expect(api.calls).toEqual([['clearTable', 'ABC234', 5]]);
  });

  it('should also put a trick away when the table is touched, but only a full one', async () => {
    await show(createExamplePlay({ trick: createExampleTrick().slice(0, 3) }));
    trick().click();
    await show(TRICK_OF_HEIDI);

    trick().click();

    expect(api.calls).toEqual([['clearTable', 'ABC234', 5]]);
  });

  describe('when a Sidi is possible', () => {
    const ASKED: TableScreen = createExampleTable({
      question: 'SidiOrNothing',
      contract: createExampleContract(),
      pass: null,
      nothing: 37,
      sidi: 38,
      millisecondsLeft: 8000,
    });

    it('should ask with the bid and the seconds that are left', async () => {
      await show(ASKED);

      await expect.element(prompt()).toMatchTextContent('Sidi auf 90 ? 8');
      await expect.element(prompt().getByRole('img', { name: '90 Ecke' })).toBeVisible();
    });

    it('should name the chance and who thinks while somebody else is asked', async () => {
      await show(
        createExampleTable({ ...ASKED, question: 'Speak', isMyTurn: false, millisecondsLeft: null }),
        createExampleRoomWith('Partner', { isAsked: true }),
      );

      await expect.element(prompt()).toMatchTextContent('Ueli überlegt … Du kannst Sidi sagen.');
    });

    it('should not ask any more once this person has said nothing or time ran out', async () => {
      await show(
        createExampleTable({ ...ASKED, question: 'Speak', isMyTurn: false, nothing: null, millisecondsLeft: null }),
        createExampleRoomWith('Partner', { isAsked: true }),
      );

      await expect.element(prompt()).toMatchTextContent('Ueli überlegt …');
      expect(prompt().element().textContent).not.toContain('Sidi');
    });

    it('should say that somebody else is asked about a Sidi', async () => {
      await show(
        createExampleTable({ ...ASKED, isMyTurn: false, sidi: null, nothing: null }),
        createExampleRoomWith('Left', { isAsked: true }),
      );

      await expect.element(prompt()).toMatchTextContent('Sagt Heidi Sidi?');
    });
  });

  describe('when a Sidi is called', () => {
    const DOUBLED: TableScreen = createExampleTable({
      isMyTurn: false,
      question: 'BarraniOrNothing',
      contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }),
    });

    it('should announce it large with its caller and keep it on the contract', async () => {
      await show(createExampleTable({ isMyTurn: false, contract: createExampleContract() }));

      await show(DOUBLED);

      await expect.poll(announced).toMatch(/Heidi\s*Sidi!/);
      await expect.element(page.getByRole('banner')).toMatchTextContent('Sidi ×2');
    });

    it('should not let the announcement cover the first card at a quick table', async () => {
      const quick: RoomScreen = createExampleRoom({ pace: createExamplePace({ speed: 'Fast' }) });
      await show(createExampleTable({ isMyTurn: false, contract: createExampleContract() }), quick);

      await show(DOUBLED, quick);
      await expect.poll(announced).toContain('Sidi!');

      await expect.poll(announced, { timeout: 1200 }).toBe('');
    });

    it('should ask the bidder about a Barrani with the name of the caller', async () => {
      await show(createExampleTable({ ...DOUBLED, isMyTurn: true, pass: null, nothing: 37, barrani: 39 }));

      await expect.element(prompt()).toMatchTextContent('Heidi sagt Sidi. Barrani?');
    });

    it('should announce a Barrani by its own name and caller', async () => {
      await show(DOUBLED);

      await show(createExamplePlay({ contract: createExampleContract({ doubled: 'SidiAndBarrani', doubledBy: 'Right' }) }));

      await expect.poll(announced).toMatch(/Trudi\s*Barrani!/);
    });

    it('should not announce it again to somebody who opens the page', async () => {
      await show(DOUBLED);

      await expect.element(page.getByRole('banner')).toMatchTextContent('Sidi ×2');
      expect(announced()).toBe('');
    });

    it('should give the room of the target to its stamp on a phone', async () => {
      const contract: ContractScreen = createExampleContract({ bid: createExampleBid({ points: 500 }) });
      const score: UsAndThem = { us: 185, them: 172 };
      await show(createExamplePlay({ score, contract }));
      await useScreen(390, 844);
      await expect.element(page.getByText('Ziel', { exact: true })).toBeVisible();

      await show(createExamplePlay({ score, contract: { ...contract, doubled: 'Sidi', doubledBy: 'Right' } }));

      const stamp: DOMRect = page.getByText('Sidi ×2').first().element().getBoundingClientRect();
      const menu: DOMRect = page.getByRole('button', { name: 'Menü' }).element().getBoundingClientRect();
      expect(stamp.right).toBeLessThanOrEqual(menu.left);
      await expect.element(page.getByText('Ziel', { exact: true })).not.toBeVisible();
    });

    it('should leave the menu to the finger on the smallest phone, however long the bid', async () => {
      const bid: Bid = createExampleBid({ points: 500 });
      const contract: ContractScreen = createExampleContract({ bid, doubled: 'SidiAndBarrani', doubledBy: 'Right' });
      await show(createExamplePlay({ score: { us: 185, them: 172 }, contract }));

      await useScreen(320, 568);

      expect(reachableWidth(page.getByRole('button', { name: 'Menü' }).element())).toBe(48);
    });
  });

  describe('when the table counts along', () => {
    const NOTHING_YET: CountScreen = createExampleCount({ cardPoints: { us: 0, them: 0 }, trumpsLeft: null });
    /** The most that has to stand in the head: four digits for both teams, the longest name of a bid, and a Barrani. */
    const LONGEST: Partial<TableScreen> = {
      score: { us: 1985, them: 1972 },
      target: 2000,
      contract: createExampleContract({
        bid: createExampleBid({ points: 500 }),
        by: 'Partner',
        doubled: 'SidiAndBarrani',
        doubledBy: 'Partner',
      }),
    };

    /** Where the felt begins: so high is all that stands above it. */
    function feltTop(): number {
      return page.getByRole('main').element().getBoundingClientRect().top;
    }

    function topsOfTheSides(): number[] {
      return ['Heidi', 'Trudi'].map((name: string) => page.getByText(name).first().element().getBoundingClientRect().top);
    }

    it('should show what was played below the score, mark the bid in the head alone, and say so', async () => {
      await show(createExamplePlay({ count: createExampleCount({ cardPoints: { us: 43, them: 72 } }) }));
      const count: CountScreen = createExampleCount({ cardPoints: { us: 43, them: 114 }, trumpsLeft: 0, isMade: true });

      await show(createExamplePlay({ question: 'None', result: createExampleResult(), count }));

      await expect.element(page.getByRole('img', { name: 'Kartenpunkte: Wir 43, Gegner 114' })).toBeVisible();
      await expect.element(page.getByText('Trümpfe übrig')).toBeVisible();
      await expect.element(page.getByRole('banner').getByRole('img', { name: '90 Ecke, geschafft', exact: true })).toBeVisible();
      await expect.element(page.getByRole('dialog').getByRole('img', { name: '90 Ecke', exact: true })).toBeVisible();
      await expect.element(page.getByText('90 Ecke geschafft.')).toBeInTheDocument();
    });

    it.each([
      { width: 360, height: 740 },
      { width: 1280, height: 800 },
    ])('should keep the height of the head from the first bid to the result on $width x $height', async ({ width, height }) => {
      const tables: TableScreen[] = [
        createExampleTable({ count: NOTHING_YET }),
        createExampleTable({ count: NOTHING_YET, contract: createExampleContract() }),
        createExampleTable({ count: NOTHING_YET, ...LONGEST }),
        createExamplePlay({ count: createExampleCount({ trumpsLeft: null }) }),
        createExamplePlay({ count: createExampleCount({ isMade: false }), ...LONGEST }),
        createExamplePlay({ count: createExampleCount({ isMade: true }), ...LONGEST, question: 'None', result: createExampleResult() }),
      ];
      const heights: number[] = [];
      await show(createExamplePlay());
      await useScreen(width, height);
      const withoutCounting: number = feltTop();

      for (const table of tables) {
        await show(table);
        heights.push(feltTop());
      }

      expect(withoutCounting).toBe(56);
      expect(heights).toEqual(tables.map(() => 80));
    });

    it.each([
      { width: 375, height: 667 },
      { width: 740, height: 360 },
    ])('should leave the names at both sides where they are without it, on $width x $height', async ({ width, height }) => {
      await show(createExamplePlay());
      await useScreen(width, height);
      const withoutCounting: number[] = topsOfTheSides();

      await show(createExampleTable({ count: NOTHING_YET }));
      const whileBidding: number[] = topsOfTheSides();
      await show(createExamplePlay({ count: createExampleCount() }));

      expect(whileBidding).toEqual(withoutCounting);
      expect(topsOfTheSides()).toEqual(withoutCounting);
    });

    it.each([
      { width: 375, height: 560 },
      { width: 1366, height: 630 },
    ])('should not push names and bids onto each other in a low window ($width x $height)', async ({ width, height }) => {
      const leader: Partial<SeatScreen> = { lastCall: { number: 1, kind: 'Bid' }, lastBid: createExampleBid(), playsFirst: true };
      await show(createExampleTable({ count: NOTHING_YET }), createExampleRoomWith('Partner', leader));

      await useScreen(width, height);

      const felt: Locator = page.getByRole('main');
      const [partner, leads, me] = ['Ueli', 'spielt aus', 'Du'].map((text: string) => felt.getByText(text, { exact: true }).element());
      const bid: Element = felt.getByRole('img', { name: '90 Ecke' }).element();
      expect(overlapping({ partner: partner!, bid, leads: leads!, me: me! })).toEqual([]);
    });

    it.each([
      { width: 320, isMade: null },
      { width: 320, isMade: true },
      { width: 320, isMade: false },
      { width: 360, isMade: true },
    ])(
      'should have room for the fullest head on a phone of $width pixels, also with wide letters, when the mark is $isMade',
      async ({ width, isMade }) => {
        useWideFont();
        await show(createExamplePlay({ count: createExampleCount({ cardPoints: { us: 104, them: 53 }, isMade }), ...LONGEST }));

        await useScreen(width, 740);

        const head: Locator = page.getByRole('banner');
        const stamp: Element = head.getByText('Barrani ×4').first().element();
        const howOften: Range = document.createRange();
        howOften.setStart(stamp.firstChild!, 'Barrani '.length);
        howOften.setEnd(stamp.firstChild!, 'Barrani ×4'.length);
        expect(
          overlapping({
            us: head.getByText('1985').element(),
            them: head.getByText('1972').element(),
            bid: head.getByRole('img', { name: /^General Ecke/ }).element(),
            stamp,
            menu: head.getByRole('button', { name: 'Menü' }).element(),
            points: page.getByRole('img', { name: /^Kartenpunkte/ }).element(),
            trumps: page.getByText('Trümpfe übrig').element().parentElement!,
            partner: page.getByRole('main').getByText('Ueli').element(),
          }),
        ).toEqual([]);
        expect(isWithin(howOften, stamp)).toBe(true);
      },
    );

    it('should lie in a free corner of the felt on a phone on its side, and only while cards are played', async () => {
      useWideFont();
      await show(createExampleTable({ count: NOTHING_YET, ...LONGEST }));
      await useScreen(740, 360);
      const count: Element = document.querySelector('app-count')!;
      const isSeenWhileBidding: boolean = count.checkVisibility();

      await show(createExamplePlay({ count: createExampleCount(), ...LONGEST, trick: createExampleTrick(), isTrickFull: true }));
      await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));

      const felt: Locator = page.getByRole('main');
      const [ueli, heidi] = ['Ueli', 'Heidi'].map((name: string) => felt.getByText(name).element());
      const overlaps: string[] = felt
        .getByRole('img')
        .elements()
        .flatMap((card: Element) => overlapping({ count, ueli: ueli!, heidi: heidi!, [card.getAttribute('alt')!]: card }));
      const { left, top }: DOMRect = count.getBoundingClientRect();
      expect(isSeenWhileBidding).toBe(false);
      expect([left, top, feltTop()]).toEqual([0, 56, 56]);
      expect(overlaps).toEqual([]);
    });
  });

  it.each([
    { target: 200, scores: [0, 27, 102] },
    { target: 2000, scores: [0, 157, 1985] },
  ])('should have room for as many digits as $target has, so that nothing moves in the head while the points grow', async (game) => {
    const places: number[][] = [];
    await show(createExamplePlay({ target: game.target }));
    await useScreen(320, 568);

    for (const points of game.scores) {
      await show(createExamplePlay({ target: game.target, score: { us: points, them: points } }));
      places.push(
        ['Gegner', 'Ziel', 'Trudi spielt'].map(
          (text: string) => page.getByRole('banner').getByText(text, { exact: true }).element().getBoundingClientRect().left,
        ),
      );
    }

    expect(places).toEqual(game.scores.map(() => places[0]));
  });

  it.each([320, 390, 1280])(
    'should keep the bid clear of the name above it, in a head that is no higher for it, %i px wide',
    async (width) => {
      await show(createExamplePlay());
      await useScreen(width, 800);

      const head: Locator = page.getByRole('banner');
      const name: DOMRect = head.getByText('Trudi spielt').element().getBoundingClientRect();
      const bid: DOMRect = head.getByRole('img', { name: '90 Ecke' }).element().getBoundingClientRect();
      expect(bid.top - name.bottom).toBeGreaterThanOrEqual(4.9);
      expect(head.element().getBoundingClientRect().height).toBe(56);
    },
  );

  it('should not let a touch through that only closes the last trick', async () => {
    await show(createExamplePlay({ lastTrick: createExampleTrick() }));
    const card: Element = page.getByRole('button', { name: 'Schaufel Ass' }).element();

    await press(page.getByRole('button', { name: 'Letzter Stich' }));

    await expect.poll(() => card.closest('[inert]')).not.toBeNull();
    await press(page.getByRole('button', { name: 'Schliessen' }));
    await expect.poll(() => card.closest('[inert]')).toBeNull();
  });

  it('should offer no last trick before there is one', async () => {
    await show(createExamplePlay({ lastTrick: [] }));

    await expect.element(prompt()).toBeVisible();
    expect(page.getByRole('button', { name: 'Letzter Stich' }).elements()).toEqual([]);
  });

  it('should show the last trick again while the next one is played', async () => {
    await show(createExamplePlay({ lastTrick: createExampleTrick('Partner'), trick: [] }));

    await press(page.getByRole('button', { name: 'Letzter Stich' }));

    await expect.element(page.getByRole('img', { name: 'Herz König von Ueli' })).toBeVisible();
    await show(createExamplePlay({ lastTrick: [{ card: 'clubs-6', place: 'Me', isWinning: true }], trick: [], moment: 9 }));
    await expect.element(page.getByRole('img', { name: 'Herz König von Ueli' })).toBeVisible();
    await press(page.getByRole('button', { name: 'Schliessen' }));
    await press(page.getByRole('button', { name: 'Letzter Stich' }));
    await expect.element(page.getByRole('img', { name: 'Kreuz 6 von Du' })).toBeVisible();
  });

  it('should need no scroll bar while the cards of the last trick come flying', async () => {
    await show(createExamplePlay({ lastTrick: createExampleTrick() }));
    await press(page.getByRole('button', { name: 'Letzter Stich' }));
    const sheet: Element = page.getByRole('heading', { name: 'Letzter Stich' }).element().parentElement!;

    const tooMuch: number[] = [0, 50, 100, 400].map((time: number) => {
      for (const animation of document.getAnimations()) {
        animation.pause();
        animation.currentTime = time;
      }

      return Math.max(sheet.scrollWidth - sheet.clientWidth, sheet.scrollHeight - sheet.clientHeight);
    });

    expect(tooMuch).toEqual([0, 0, 0, 0]);
  });

  it('should name whoever has the highest bid and make that bid stand out', async () => {
    const lastBid = createExampleBid();
    const room: RoomScreen = createExampleRoomWith('Right', { lastCall: { number: 2, kind: 'Bid' }, lastBid });

    await show(createExampleTable({ contract: createExampleContract({ by: 'Right' }) }), room);
    const highest: string = opacityOfTheBidAtTheTable();
    await show(createExampleTable({ contract: createExampleContract({ by: 'Left' }) }), room);
    const outbid: string = opacityOfTheBidAtTheTable();

    expect([highest, outbid]).toEqual(['1', '0.6']);
    await expect.element(page.getByRole('banner')).toMatchTextContent(/Heidi bietet\s*90/);
    await show(createExamplePlay({ contract: createExampleContract({ by: 'Me' }) }));
    await expect.element(page.getByRole('banner')).toMatchTextContent(/Wir\s*0\s*Gegner\s*0\s*Ziel\s*200\s*Du spielst\s*90/);
  });

  it('should not darken the hand while one bids', async () => {
    await show(createExampleTable());

    const card: Element = page.getByRole('group', { name: 'Deine Karten' }).getByRole('img').first().element().parentElement!;

    expect(getComputedStyle(card).filter).toBe('none');
  });

  it('should offer no Sidi when the rules know none', async () => {
    await show(createExampleTable(), createExampleRoom({ rules: createExampleRules({ doubling: 'None' }) }));

    await expect.element(page.getByRole('button', { name: 'Passen' })).toBeEnabled();
    expect(page.getByRole('button', { name: 'Sidi sagen' }).elements()).toEqual([]);
  });

  it('should make heard what happens, unless it is switched off in the menu', async () => {
    const played = vi.spyOn(TestBed.inject(Sounds), 'play');
    await show(createExamplePlay({ isMyTurn: false }));
    await show(createExamplePlay({ isMyTurn: false, moment: 2, trick: createExampleTrick().slice(1, 2) }));

    await press(page.getByRole('button', { name: 'Menü' }));
    await press(page.getByRole('switch', { name: 'Ton' }));

    expect(played.mock.calls).toEqual([['card']]);
    expect(TestBed.inject(Sounds).isOn()).toBe(false);
  });

  it('should fetch all cards at once, so that none is white when it falls', async () => {
    const fetched: string[] = [];
    vi.spyOn(HTMLImageElement.prototype, 'src', 'set').mockImplementation((address: string) => fetched.push(address));

    await show(createExamplePlay({ hand: [] }));

    await expect.poll(() => new Set(fetched).size).toBeGreaterThanOrEqual(36);
    expect(fetched).toContain('decks/french-jass/clubs-queen.webp');
  });

  it('should tell of changed rules before one agrees to another game', async () => {
    const over: TableScreen = createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: true }) });
    await show(over);

    await show(over, createExampleRoom({ rules: createExampleRules({ target: 500 }), preset: 'Custom', rulesBy: 'Beat' }));

    await expect
      .element(page.getByRole('dialog'))
      .toMatchTextContent('Beat hat die Regeln geändert: Zielpunkte: 500 (geschrieben 50). Bereit?');
  });

  describe('when another deck is chosen in the middle of a game', () => {
    const ROOM: RoomScreen = createExampleRoomWith('Right', { lastCall: { number: 2, kind: 'Bid' }, lastBid: createExampleBid() });

    /** Everything that can be read or heard, also where it is folded in at the moment. */
    function words(): string {
      const element: HTMLElement = fixture.nativeElement as HTMLElement;
      const names: (string | null)[] = [...element.querySelectorAll('[alt], [aria-label]')].map(
        (named: Element) => named.getAttribute('alt') ?? named.getAttribute('aria-label'),
      );

      return [element.textContent, ...names].join(' ');
    }

    async function lookAtDecks(): Promise<void> {
      await press(page.getByRole('button', { name: 'Menü' }));
      await press(page.getByRole('button', { name: /^Kartenbild/ }));
    }

    it('should change pictures, symbols and words at once, and make no noise about it', async () => {
      const played = vi.spyOn(TestBed.inject(Sounds), 'play');
      await show(createExampleTable());
      await show(createExampleTable({ contract: createExampleContract() }), ROOM);
      await expect.element(page.getByText('Trudi bietet 90 Ecke.')).toBeInTheDocument();
      const before: string = words();
      played.mockClear();

      await lookAtDecks();
      await press(page.getByRole('button', { name: 'Deutschschweizer Karten' }));
      await press(page.getByRole('button', { name: 'Schliessen' }));

      await expect.element(page.getByRole('button', { name: 'Rosen 6' })).toBeVisible();
      await expect.element(page.getByRole('img', { name: 'Schilten Ass' })).toHaveAttribute('src', 'decks/swiss-hasle/spades-ace.webp');
      await expect.element(page.getByRole('banner').getByRole('img', { name: '90 Schellen' })).toBeVisible();
      await expect.element(page.getByRole('main').getByRole('img', { name: '90 Schellen' })).toBeVisible();
      await expect.element(page.getByRole('button', { name: '40 Schilten bieten' })).toBeVisible();
      expect(before).toContain('Trumpf-Bauer');
      expect(before).toContain('Herz 6');
      expect(words()).not.toMatch(/Herz|Schaufel|Ecke|Kreuz|Bauer|Dame/);
      expect(played).not.toHaveBeenCalled();
    });

    it('should have the menu out of the way while one looks, and keep the table from being touched', async () => {
      const isOpen = (selector: string): boolean => document.querySelector(selector)!.matches(':popover-open');
      await show(createExamplePlay());
      const card: Element = page.getByRole('button', { name: 'Schaufel Ass' }).element();

      await lookAtDecks();
      await expect.element(page.getByRole('button', { name: 'Pokerkarten' })).toBeVisible();

      expect([isOpen('app-deck-sheet'), isOpen('#table-menu')]).toEqual([true, false]);
      await expect.poll(() => card.closest('[inert]')).not.toBeNull();
      await press(page.getByRole('button', { name: 'Schliessen' }));
      await expect.poll(() => card.closest('[inert]')).toBeNull();
    });

    it.each([
      { screen: 'a phone', width: 390, height: 844 },
      { screen: 'a very small phone', width: 320, height: 568 },
      { screen: 'a phone on its side', width: 844, height: 390 },
      { screen: 'a computer', width: 1280, height: 640 },
    ])('should leave the own hand in sight on $screen', async ({ width, height }) => {
      await show(createExamplePlay());
      await useScreen(width, height);

      await lookAtDecks();
      await expect.element(page.getByRole('button', { name: 'Pokerkarten' })).toBeVisible();

      const sheet: DOMRect = page.getByRole('dialog', { name: 'Kartenbild' }).element().getBoundingClientRect();
      expect(sheet.top).toBeGreaterThanOrEqual(0);
      expect(sheet.bottom).toBeLessThanOrEqual(page.getByRole('button', { name: 'Schaufel Ass' }).element().getBoundingClientRect().top);
    });

    it('should lead keys back to the menu they came from', async () => {
      await show(createExamplePlay());
      await lookAtDecks();
      await expect.element(page.getByRole('dialog', { name: 'Kartenbild' })).toHaveFocus();

      await userEvent.keyboard('{Escape}');

      await expect.element(page.getByRole('button', { name: 'Menü' })).toHaveFocus();
    });
  });

  it('should name a card that was touched once, instead of the trick it clears away', async () => {
    vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: false } as MediaQueryList);
    await show(createExamplePlay({ trick: createExampleTrick('Me'), isTrickFull: true }));

    await press(page.getByRole('button', { name: 'Schaufel Ass' }));
    await expect.element(prompt()).toMatchTextContent('Schaufel Ass: nochmals tippen zum Spielen');
    await show(createExamplePlay({ isMyTurn: false }));
    await show(createExamplePlay());

    await expect.element(prompt()).toMatchTextContent('Du bist an der Reihe');
    expect(api.calls).toEqual([]);
  });

  it('should put a lifted card back with a touch on the table, and only with the next one the trick away', async () => {
    vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: false } as MediaQueryList);
    await show(createExamplePlay({ trick: createExampleTrick('Me'), isTrickFull: true }));
    await press(page.getByRole('button', { name: 'Schaufel Ass' }));
    await expect.element(prompt()).toMatchTextContent('Schaufel Ass: nochmals tippen zum Spielen');

    trick().click();
    await expect.element(page.getByRole('button', { name: 'Dein Stich: wegräumen' })).toBeVisible();
    const afterTheFirst: unknown[] = [...api.calls];
    trick().click();

    expect(afterTheFirst).toEqual([]);
    expect(api.calls).toEqual([['clearTable', 'ABC234', 1]]);
  });

  it('should call for attention in the title of the page as long as it is the own turn', async () => {
    const title: Title = TestBed.inject(Title);

    await show(createExamplePlay());
    const onTheOwnTurn: string = title.getTitle();
    await show(createExamplePlay({ isMyTurn: false }));

    expect([onTheOwnTurn, title.getTitle()]).toEqual(['Du bist an der Reihe!', 'Sidi Barrani']);
  });

  it('should tell somebody who only hears it what the others play', async () => {
    await show(createExamplePlay({ isMyTurn: false }));

    await show(createExamplePlay({ isMyTurn: false, moment: 2, trick: createExampleTrick().slice(1, 2) }));

    await expect.element(page.getByText('Trudi spielt Herz 7.')).toBeInTheDocument();
  });

  it.each([{ seat: { isPresent: false } }, { seat: { hasStandIn: true } }])(
    'should offer the way back to somebody the table has given up ($seat)',
    async ({ seat }) => {
      let back: number = 0;
      fixture.componentInstance.back.subscribe(() => back++);
      await show(createExamplePlay({ isMyTurn: false }), createExampleRoomWith('Me', seat));

      await press(page.getByRole('button', { name: 'Ich bin wieder da' }));

      expect(back).toBe(1);
    },
  );

  it('should show the rules that are in force', async () => {
    await show(createExamplePlay());

    await press(page.getByRole('button', { name: 'Menü' }));
    await expect.element(page.getByText('Hausregeln')).toBeVisible();
    await press(page.getByRole('button', { name: 'Alle Regeln ansehen' }));

    await expect.element(page.getByText('in Zehnern, gerundet')).toBeVisible();
  });

  describe('when somebody comes or goes', () => {
    const WITH_DORA: RoomScreen = createExampleRoomWith('Left', { isFree: false, name: 'Dora' });

    it('should say so in the middle, and to somebody who only hears it', async () => {
      await show(createExamplePlay(), WITH_DORA);

      await show(createExamplePlay(), createExampleRoom({ isPlaying: true }));

      await expect.poll(announced).toBe('Dora ist gegangen, eine KI spielt weiter');
      expect(page.getByText('Dora ist gegangen, eine KI spielt weiter').elements().length).toBe(2);
    });

    it('should also be seen by somebody who is reading the result', async () => {
      const over: TableScreen = createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: true }) });
      const layer = (selector: string): number => Number(getComputedStyle(document.querySelector(selector)!).zIndex);
      await show(over);

      await show(over, WITH_DORA);

      await expect.poll(announced).toBe('Dora kommt dazu');
      expect(layer('app-announcement')).toBeGreaterThan(layer('app-round-result'));
    });

    it('should leave the names at both sides free on a phone', async () => {
      const box = (text: string): DOMRect => page.getByText(text).first().element().getBoundingClientRect();
      await show(createExampleTable(), WITH_DORA);
      await useScreen(390, 844);

      await show(createExampleTable(), createExampleRoom({ isPlaying: true }));
      await expect.poll(announced).toBe('Dora ist gegangen, eine KI spielt weiter');
      await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));

      const sentence: DOMRect = document.querySelector('app-announcement .who')!.getBoundingClientRect();
      expect(sentence.left).toBeGreaterThan(box('Heidi').right);
      expect(sentence.right).toBeLessThan(box('Trudi').left);
    });

    it('should not stand in the way of a Sidi', async () => {
      const contract = createExampleContract();
      await show(createExampleTable({ contract }), WITH_DORA);

      await show(createExampleTable({ contract: { ...contract, doubled: 'Sidi', doubledBy: 'Right' } }));

      await expect.poll(announced).toMatch(/Trudi\s*Sidi!/);
    });
  });

  describe('when a game has come to its end', () => {
    const PLAYING: TableScreen = createExamplePlay({ isMyTurn: false, question: 'None' });
    const confetti = (): Element | null => document.querySelector('app-confetti');

    function overWith(hasWon: boolean | null): TableScreen {
      return { ...PLAYING, result: createExampleResult({ hasWon }) };
    }

    it('should throw confetti for whoever has won, and leave every button to the finger meanwhile', async () => {
      await show(PLAYING);

      await show(overWith(true));

      expect(confetti()).not.toBeNull();
      const again: Element = page.getByRole('button', { name: /^Nochmals spielen/ }).element();
      expect(reachableWidth(again)).toBe(Math.floor(again.getBoundingClientRect().width));
      await expect.poll(confetti, { timeout: 3000 }).toBeNull();
    });

    it.each([
      { who: 'whoever has lost', hasWon: false },
      { who: 'a round', hasWon: null },
    ])('should throw none for $who', async ({ hasWon }) => {
      await show(PLAYING);

      await show(overWith(hasWon));

      await expect.element(page.getByRole('dialog')).toBeVisible();
      expect(confetti()).toBeNull();
    });

    it('should throw none for somebody who only opens the page', async () => {
      await show(overWith(true));

      await expect.element(page.getByText('Gewonnen!')).toBeVisible();
      expect(confetti()).toBeNull();
    });

    it('should throw none for whoever has switched movement off', async () => {
      vi.spyOn(window, 'matchMedia').mockImplementation((query) => ({ matches: query.includes('reduced-motion') }) as MediaQueryList);
      await show(PLAYING);

      await show(overWith(true));

      await expect.element(page.getByText('Gewonnen!')).toBeVisible();
      expect(confetti()).toBeNull();
    });
  });

  it('should say in the middle who has switched the counting aid', async () => {
    await show(createExamplePlay(), createExampleRoom());

    await show(createExamplePlay(), createExampleRoom({ pace: createExamplePace({ countAlong: true }), countAlongBy: 'Beat' }));

    await expect.poll(announced).toBe('Beat schaltet die Zählhilfe ein');
    expect(page.getByText('Beat schaltet die Zählhilfe ein').elements().length, 'once to be seen, once to be heard').toBe(2);
  });

  describe('when the menu lies beside the cards, in a wide window', () => {
    function menu(): HTMLElement {
      return document.querySelector<HTMLElement>('#table-menu')!;
    }

    async function openMenu(countAlong: boolean, height: number): Promise<void> {
      await show(
        createExamplePlay({ count: countAlong ? createExampleCount() : null }),
        createExampleRoom({ pace: createExamplePace({ countAlong }) }),
      );
      await useScreen(1030, height);
      await press(page.getByRole('button', { name: 'Menü' }));
    }

    it.each([
      { title: 'while the table counts along', countAlong: true },
      { title: 'while it does not', countAlong: false },
    ])('should be as high as what is in it, and only scroll where the window is too low for that, $title', async ({ countAlong }) => {
      await openMenu(countAlong, 1130);
      const highest: number = menu().offsetHeight;
      const free: number = menu().getBoundingClientRect().bottom - menu().lastElementChild!.getBoundingClientRect().bottom;

      const { scrolling, cutOff } = await lowerScreen(menu(), 1130, 700);

      expect(scrolling).toEqual(cutOff);
      expect(cutOff).toContain(700);
      expect(cutOff).not.toContain(1130);
      expect(highest).toBeLessThan(1130 - 72);
      expect(free, 'the empty space at the end').toBeGreaterThanOrEqual(24);
      expect(menu().getBoundingClientRect().bottom, 'down to the edge of a low window').toBe(700 - 8);
    });

    it('should be covered by a page that opens from it, also where that one has less to say', async () => {
      await openMenu(false, 1130);

      await press(page.getByRole('button', { name: 'So geht es' }));

      const above: DOMRect = page.getByRole('dialog', { name: 'So geht es' }).element().getBoundingClientRect();
      const below: DOMRect = menu().getBoundingClientRect();
      expect([above.top, above.left, above.right]).toEqual([below.top, below.left, below.right]);
      expect(above.bottom).toBeGreaterThanOrEqual(below.bottom);
    });
  });

  it('should have friends invited from the menu, but not to a table alone', async () => {
    await show(createExamplePlay());
    await press(page.getByRole('button', { name: 'Menü' }));
    const withFriends: number = page.getByRole('button', { name: 'Freunde einladen' }).elements().length;

    await show(createExamplePlay(), createExampleRoom({ isShared: false, canInvite: false }));

    expect(withFriends).toBe(1);
    await expect.element(page.getByRole('button', { name: 'Spiel beenden' })).toBeVisible();
    expect(page.getByRole('button', { name: 'Freunde einladen' }).elements()).toEqual([]);
  });

  it('should let the AI stand in for the person whose button it is', async () => {
    await show(createExamplePlay(), createExampleRoomWith('Left', { isFree: false, isPresent: false, canStandIn: true }));

    await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

    expect(api.calls).toEqual([['standIn', 'ABC234', 3]]);
  });

  it("should call the own bid one's own in the result, and go on from there", async () => {
    await show(createExamplePlay({ question: 'None', contract: createExampleContract({ by: 'Me' }), result: createExampleResult() }));

    await press(page.getByRole('dialog').getByRole('button', { name: 'Weiter' }));

    await expect.element(page.getByRole('dialog')).toMatchTextContent('90 von dir geschafft');
    expect(api.calls).toEqual([['getReady', 'ABC234', true, createExampleRules()]]);
  });

  it('should mark whose turn it is without repeating the bid', async () => {
    await show(createExamplePlay());

    await expect.element(prompt()).toMatchTextContent('Du bist an der Reihe');
    expect(prompt().getByRole('img').elements()).toEqual([]);
  });

  it('should change the pace for the whole table', async () => {
    await show(createExamplePlay());

    await press(page.getByRole('button', { name: 'Menü' }));
    await press(page.getByRole('switch', { name: 'Stiche von Hand wegräumen' }));

    expect(api.calls).toEqual([['changePace', 'ABC234', createExamplePace({ clearByHand: false })]]);
  });
});
