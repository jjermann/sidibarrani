import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Locator, page, userEvent } from 'vitest/browser';
import { RoomScreen, TableScreen } from '../api/types';
import { Sounds } from '../shared/sounds';
import {
  createExampleBid,
  createExampleContract,
  createExamplePlay,
  createExampleResult,
  createExampleRoom,
  createExampleRoomWith,
  createExampleRules,
  createExampleTable,
  createExampleTrick,
} from '../testing/example-factories';
import { press } from '../testing/page';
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

      await expect.element(page.getByRole('main')).toMatchTextContent(/Heidi\s*Sidi!/);
      await expect.element(page.getByRole('banner')).toMatchTextContent('Sidi ×2');
    });

    it('should ask the bidder about a Barrani with the name of the caller', async () => {
      await show(createExampleTable({ ...DOUBLED, isMyTurn: true, pass: null, nothing: 37, barrani: 39 }));

      await expect.element(prompt()).toMatchTextContent('Heidi sagt Sidi. Barrani?');
    });

    it('should announce a Barrani by its own name and caller', async () => {
      await show(DOUBLED);

      await show(createExamplePlay({ contract: createExampleContract({ doubled: 'SidiAndBarrani', doubledBy: 'Right' }) }));

      await expect.element(page.getByRole('main')).toMatchTextContent(/Trudi\s*Barrani!/);
    });

    it('should not announce it again to somebody who opens the page', async () => {
      await show(DOUBLED);

      await expect.element(page.getByRole('banner')).toMatchTextContent('Sidi ×2');
      await expect.element(page.getByRole('main')).not.toMatchTextContent('Sidi!');
    });
  });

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

    await expect.element(page.getByRole('img', { name: 'Herz König' })).toBeVisible();
  });

  it('should name whoever has the highest bid and make that bid stand out', async () => {
    const lastBid = createExampleBid();
    const room: RoomScreen = createExampleRoomWith('Right', { lastCall: { number: 2, kind: 'Bid' }, lastBid });

    await show(createExampleTable({ contract: createExampleContract({ by: 'Right' }) }), room);
    const highest: string = opacityOfTheBidAtTheTable();
    await show(createExampleTable({ contract: createExampleContract({ by: 'Left' }) }), room);
    const outbid: string = opacityOfTheBidAtTheTable();

    expect([highest, outbid]).toEqual(['1', '0.6']);
    await expect.element(page.getByRole('banner')).toMatchTextContent('Heidi');
  });

  it('should not darken the hand while one bids', async () => {
    await show(createExampleTable());

    const card: Element = page.getByRole('group', { name: 'Deine Karten' }).getByRole('img').first().element().parentElement!;

    expect(getComputedStyle(card).filter).toBe('none');
  });

  it('should offer no Sidi when the rules know none', async () => {
    await show(createExampleTable(), createExampleRoom({ rules: createExampleRules({ doubling: 'None' }) }));

    await expect.element(page.getByRole('button', { name: 'Weiter' })).toBeEnabled();
    expect(page.getByRole('button', { name: 'Sidi sagen' }).elements()).toEqual([]);
  });

  it('should make heard what happens, unless it is switched off in the menu', async () => {
    const played = vi.spyOn(TestBed.inject(Sounds), 'play');
    await show(createExamplePlay({ isMyTurn: false }));
    await show(createExamplePlay({ isMyTurn: false, moment: 2, trick: createExampleTrick().slice(1, 2) }));

    await press(page.getByRole('button', { name: 'Menü' }));
    await press(page.getByRole('switch', { name: 'Töne' }));

    expect(played.mock.calls).toEqual([['card']]);
    expect(TestBed.inject(Sounds).isOn()).toBe(false);
  });

  it('should show the cards of the deck chosen in the menu', async () => {
    await show(createExamplePlay());

    await press(page.getByRole('button', { name: 'Menü' }));
    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Kartenbild' }), 'Französische Karten');

    await expect
      .poll(() => page.getByRole('img', { name: 'Schaufel Ass' }).element().getAttribute('src'))
      .toBe('/decks/french-bellot/spades-ace.webp');
  });

  it('should let the AI stand in for the person whose button it is', async () => {
    await show(createExamplePlay(), createExampleRoomWith('Left', { kind: 'Person', isPresent: false, canStandIn: true }));

    await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

    expect(api.calls).toEqual([['standIn', 'ABC234', 3]]);
  });

  it('should lead back to the lobby after a game without a question', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    await show(createExamplePlay({ question: 'None', result: createExampleResult({ hasWon: false }) }));

    await press(page.getByRole('button', { name: 'Zurück zur Lobby' }));

    expect(api.calls).toEqual([['leave', 'ABC234']]);
    expect(left).toBe(1);
  });

  it('should only leave the game when that is really meant', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    const question = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValueOnce(true);
    await show(createExamplePlay());
    await press(page.getByRole('button', { name: 'Menü' }));

    await press(page.getByRole('button', { name: 'Spiel verlassen' }));
    const afterNo: unknown[] = [...api.calls];
    await press(page.getByRole('button', { name: 'Spiel verlassen' }));

    expect(question).toHaveBeenCalledTimes(2);
    expect(afterNo).toEqual([]);
    expect(api.calls).toEqual([['leave', 'ABC234']]);
    expect(left).toBe(1);
  });

  it("should call the own bid one's own in the result, and go on from there", async () => {
    await show(createExamplePlay({ question: 'None', contract: createExampleContract({ by: 'Me' }), result: createExampleResult() }));

    await press(page.getByRole('dialog').getByRole('button', { name: 'Weiter' }));

    await expect.element(page.getByRole('dialog')).toMatchTextContent('90 von dir geschafft');
    expect(api.calls).toEqual([['getReady', 'ABC234', true]]);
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

    expect(api.calls).toEqual([['changePace', 'ABC234', { speed: 'Normal', clearByHand: false }]]);
  });
});
