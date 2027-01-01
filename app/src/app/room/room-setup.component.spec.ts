import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { RoomScreen, RuleSet, SeatScreen } from '../api/types';
import { Me } from '../shared/me';
import { createExampleRoom, createExampleRules, createExampleSeat } from '../testing/example-factories';
import { press, useScreen } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { RoomSetupComponent } from './room-setup.component';

const ANNA: SeatScreen = createExampleSeat({ seat: 0, place: 'Me', isFree: false, name: 'Anna', isMe: true });
const TRUDI: SeatScreen = createExampleSeat({ seat: 1, place: 'Right', name: 'Trudi' });
const UELI: SeatScreen = createExampleSeat({ seat: 2, place: 'Partner', name: 'Ueli' });
const BEAT: SeatScreen = createExampleSeat({ seat: 3, place: 'Left', isFree: false, name: 'Beat' });
const HEIDI: SeatScreen = createExampleSeat({ seat: 3, place: 'Left', name: 'Heidi' });

const ALONE: Partial<RoomScreen> = { isShared: false, canInvite: false, seats: [ANNA, TRUDI, UELI, HEIDI] };
/** Somebody who has no seat, before a game and during one. */
const GUEST: Partial<RoomScreen> = { isSeated: false, canSetUp: false, canGetReady: false, canInvite: false };
const LATE: Partial<RoomScreen> = { ...GUEST, isPlaying: true };
/** Somebody who has sat down during a round and waits for the next deal. */
const NEW: Partial<RoomScreen> = { isPlaying: true, canSetUp: false, canGetReady: false };

describe('RoomSetupComponent', () => {
  let fixture: ComponentFixture<RoomSetupComponent>;
  let api: RoomApiStub;

  async function show(overrides: Partial<RoomScreen>): Promise<void> {
    fixture.componentRef.setInput('room', createExampleRoom(overrides));
    await fixture.whenStable();
  }

  /** What stands on the seats, from the top in the order of the cards. */
  function seats(): string[] {
    return page
      .getByRole('article')
      .elements()
      .map((seat: Element) => (seat as HTMLElement).innerText.replaceAll(/\s+/g, ' ').trim());
  }

  /** At the bottom, with what there is to say and the button that begins. */
  function bar(): Element {
    return page.getByRole('contentinfo').element();
  }

  function yellow(): string[] {
    return [...document.querySelectorAll('button.primary')]
      .filter((button) => button.checkVisibility())
      .map((button) => button.textContent.trim());
  }

  beforeEach(() => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
    TestBed.inject(Me).name.set('Anna');
    fixture = TestBed.createComponent(RoomSetupComponent);
  });

  afterEach(() => {
    localStorage.clear();
  });

  describe('when somebody plays alone', () => {
    it('should name the three AIs, call the person "Du" and begin with one touch', async () => {
      await show(ALONE);

      await press(page.getByRole('button', { name: 'Spielen' }));

      await expect.element(page.getByRole('heading', { level: 1 })).toMatchTextContent('Allein');
      expect(seats()).toEqual(['Du', 'Trudi KI', 'Ueli KI', 'Heidi KI']);
      expect(api.calls).toEqual([['getReady', 'ABC234', true, createExampleRules()]]);
      expect(yellow()).toEqual(['Spielen']);
    });

    it('should neither invite anybody nor offer another seat', async () => {
      await show(ALONE);

      await expect.element(page.getByRole('button', { name: 'Spielen' })).toBeVisible();
      expect(page.getByRole('button', { name: /einladen|wechseln|verlassen/ }).elements()).toEqual([]);
    });

    it('should have its bar at the bottom of the screen, although the page is short', async () => {
      await show(ALONE);

      await useScreen(390, 844);

      expect(bar().getBoundingClientRect().bottom).toBe(844);
    });

    it('should set the strength of all AIs at once, and remember it for the next table', async () => {
      await show(ALONE);

      await userEvent.selectOptions(page.getByRole('combobox', { name: 'Stärke der KI' }), 'Gut');

      const levels = ['Good', 'Good', 'Good', 'Good'];
      await expect.poll(() => api.calls).toEqual([['changeLevels', 'ABC234', levels]]);
      expect(TestBed.inject(Me).levels()).toEqual(levels);
    });

    it('should let each AI have a strength of its own', async () => {
      await show(ALONE);

      await userEvent.selectOptions(page.getByRole('combobox', { name: 'Stärke der KI' }), 'Verschieden');
      const beforeAChoice: unknown[] = [...api.calls];
      await userEvent.selectOptions(page.getByRole('article').nth(2).getByRole('combobox'), 'Anfänger');

      expect(beforeAChoice).toEqual([]);
      await expect.poll(() => api.calls).toEqual([['changeLevels', 'ABC234', ['Strong', 'Strong', 'Beginner', 'Strong']]]);
    });

    it('should go on showing the strength in force when the server does not agree', async () => {
      const ofAll = page.getByRole('combobox', { name: 'Stärke der KI', exact: true });
      api.refused.add('changeLevels');
      await show(ALONE);

      await userEvent.selectOptions(ofAll, 'Gut');
      await expect.poll(() => api.calls.length).toBe(1);
      await userEvent.selectOptions(ofAll, 'Verschieden');
      const ofOne = page.getByRole('article').nth(1).getByRole('combobox');
      await userEvent.selectOptions(ofOne, 'Anfänger');
      await expect.poll(() => api.calls.length).toBe(2);

      await expect.element(ofAll).toHaveDisplayValue('Verschieden');
      await expect.element(ofOne).toHaveDisplayValue('Stark');
      await userEvent.selectOptions(ofAll, 'Stark');
      await expect.poll(() => api.calls.length).toBe(3);
      expect(TestBed.inject(Me).levels()).toEqual(['Strong', 'Strong', 'Strong', 'Strong']);
    });

    it('should show at once that the AIs differ, until they are all the same again', async () => {
      const ofAll = page.getByRole('combobox', { name: 'Stärke der KI', exact: true });
      await show({ ...ALONE, seats: [ANNA, TRUDI, { ...UELI, level: 'Beginner' }, HEIDI] });
      await expect.element(ofAll).toHaveDisplayValue('Verschieden');
      const each: number = page.getByRole('article').getByRole('combobox').elements().length;

      await userEvent.selectOptions(ofAll, 'Stark');
      await show(ALONE);

      expect(each).toBe(3);
      expect(page.getByRole('article').getByRole('combobox').elements()).toEqual([]);
    });
  });

  describe('when somebody plays with friends', () => {
    it('should have friends invited first as long as nobody else is there', async () => {
      await show({ seats: [ANNA, TRUDI, UELI, HEIDI] });

      await expect.element(page.getByRole('heading', { level: 1 })).toMatchTextContent('Mit Freunden');
      expect(seats()).toEqual(['Anna (du)', 'frei', 'frei', 'frei']);
      expect(yellow()).toEqual(['Freunde einladen']);
    });

    it('should then begin with as many AIs as seats are free', async () => {
      await show({ seats: [ANNA, TRUDI, UELI, BEAT] });

      await press(page.getByRole('button', { name: 'Mit 2 KI starten' }));

      expect(yellow()).toEqual(['Mit 2 KI starten']);
      expect(api.calls).toEqual([['getReady', 'ABC234', true, createExampleRules()]]);
    });

    it('should only ask whether one is ready where no AI is needed', async () => {
      const full: SeatScreen[] = [ANNA, { ...TRUDI, isFree: false }, { ...UELI, isFree: false }, BEAT];

      await show({ seats: full });

      await expect.element(page.getByRole('button', { name: 'Bereit' })).toHaveClass('primary');
      expect(page.getByRole('combobox', { name: 'Stärke der KI' }).elements()).toEqual([]);
    });

    it('should show the free seats to take only to somebody who wants another one', async () => {
      await show({ seats: [ANNA, TRUDI, { ...UELI, canSit: true }, BEAT] });
      const atFirst: Element[] = page.getByRole('button', { name: 'Hier sitzen' }).elements();

      await press(page.getByRole('button', { name: 'Platz wechseln' }));
      await press(page.getByRole('button', { name: 'Hier sitzen' }));

      expect(atFirst).toEqual([]);
      expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 2]]);
      await expect.poll(() => page.getByRole('button', { name: 'Hier sitzen' }).elements()).toEqual([]);
    });

    it('should let somebody stay after all who wanted another seat', async () => {
      await show({ seats: [ANNA, TRUDI, { ...UELI, canSit: true }, BEAT] });

      await press(page.getByRole('button', { name: 'Platz wechseln' }));
      await press(page.getByRole('button', { name: 'Sitzen bleiben' }));

      expect(page.getByRole('button', { name: 'Hier sitzen' }).elements()).toEqual([]);
      expect(api.calls).toEqual([]);
    });

    it('should take somebody off who is no longer there', async () => {
      await show({ seats: [ANNA, TRUDI, UELI, { ...BEAT, isPresent: false, canClear: true }] });

      await press(page.getByRole('button', { name: 'Beat vom Tisch nehmen' }));

      expect(seats()[3]).toContain('Beat nicht da');
      expect(api.calls).toEqual([['clearSeat', 'ABC234', 3]]);
    });

    it('should say who is not ready yet', async () => {
      await show({ isReady: true, waitingFor: ['Beat', 'Carla'] });

      await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat, Carla');
      await press(page.getByRole('button', { name: 'Doch nicht bereit' }));
      expect(api.calls).toEqual([['getReady', 'ABC234', false, createExampleRules()]]);
    });

    it('should keep the seat on the way to the start page, and only give it back on purpose', async () => {
      const wishes: string[] = [];
      fixture.componentInstance.home.subscribe(() => wishes.push('home'));
      fixture.componentInstance.leave.subscribe(() => wishes.push('leave'));
      await show({ seats: [ANNA, TRUDI, UELI, BEAT] });

      await press(page.getByRole('button', { name: 'Zur Startseite' }));
      await press(page.getByRole('button', { name: 'Tisch verlassen' }));

      expect(wishes).toEqual(['home', 'leave']);
    });

    it('should fit on a phone without scrolling, also when its rules take two lines', async () => {
      const rules: RuleSet = createExampleRules({ bothReachTarget: 'HigherScore' });
      await show({ preset: 'Custom', rules, seats: [ANNA, TRUDI, UELI, { ...HEIDI, canSit: true }] });

      await useScreen(390, 844);

      const main: Element = page.getByRole('main').element();
      await expect.element(page.getByText('Hausregeln, aber Beide erreichen das Ziel: wer mehr Punkte hat.')).toBeVisible();
      expect(main.scrollHeight).toBeLessThanOrEqual(main.clientHeight);
      expect(document.documentElement.scrollHeight).toBe(844);
    });

    it('should hide nothing below the bar, however much that has to say', async () => {
      const seats: SeatScreen[] = [ANNA, TRUDI, { ...UELI, canSit: true }, { ...BEAT, name: 'Annegret Hansruedi' }];
      const rules: RuleSet = createExampleRules({ sidiChance: 'InTurn' });
      await show({ seats });
      await show({ seats, preset: 'Custom', rules, rulesBy: 'Annegret Hansruedi' });
      await useScreen(390, 844);
      const lastButton: Element = page.getByRole('button', { name: 'Tisch verlassen' }).element();

      lastButton.scrollIntoView();

      const { top, bottom }: DOMRect = bar().getBoundingClientRect();
      expect(bottom).toBe(844);
      expect(lastButton.getBoundingClientRect().bottom).toBeLessThanOrEqual(top);
    });

    it('should not become wider than the smallest phone by a long name', async () => {
      await show({ isReady: true, waitingFor: ['Grossmutterannelise'] });

      await useScreen(320, 568);

      await expect.element(page.getByText('Warten auf Grossmutterannelise')).toBeVisible();
      expect(document.documentElement.scrollWidth).toBe(320);
    });
  });

  describe('when a guest has followed a link', () => {
    it('should take a free seat under the known name', async () => {
      await show({ ...GUEST, seats: [BEAT, { ...UELI, canSit: true }] });

      await press(page.getByRole('button', { name: 'Hier sitzen' }));

      expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 2]]);
      await expect.element(page.getByRole('status')).toMatchTextContent('Wähle zuerst einen Platz.');
    });

    it.each([
      { who: 'one person', seats: [BEAT, UELI], title: 'Beat lädt dich zu Sidi Barrani ein' },
      { who: 'several', seats: [ANNA, BEAT, TRUDI, UELI], title: 'Anna und Beat laden dich zu Sidi Barrani ein' },
      { who: 'nobody', seats: [TRUDI, UELI], title: 'Setz dich an den Tisch' },
    ])('should invite in the name of $who', async ({ seats, title }) => {
      await show({ ...GUEST, seats: seats.map((seat) => ({ ...seat, isMe: false })) });

      await expect.element(page.getByRole('heading', { level: 1 })).toMatchTextContent(title);
    });

    it('should ask for the name before they sit down', async () => {
      TestBed.inject(Me).name.set('');
      await show({ ...GUEST, seats: [{ ...UELI, canSit: true }] });

      await press(page.getByRole('button', { name: 'Hier sitzen' }));
      const beforeTheName: unknown[] = [...api.calls];
      await userEvent.type(page.getByLabelText('Dein Name'), 'Carla');
      await press(page.getByRole('button', { name: 'Hier sitzen' }));

      expect(beforeTheName).toEqual([]);
      expect(api.calls).toEqual([['sit', 'ABC234', 'Carla', 2]]);
    });

    it('should let them sit down where an AI plays in a running game', async () => {
      await show({ ...LATE, seats: [BEAT, { ...TRUDI, canSit: true }] });

      await press(page.getByRole('button', { name: 'Hier sitzen' }));

      expect(seats()[1]).toContain('Trudi KI');
      expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 1]]);
      await expect.element(page.getByRole('status')).toMatchTextContent('Ab der nächsten Runde spielst du mit.');
    });

    it('should show somebody who has left the running game which seat was theirs', async () => {
      await show({ ...LATE, seats: [BEAT, { ...TRUDI, canSit: true }, { ...UELI, canSit: true, isLeftByMe: true }] });

      await expect.element(page.getByRole('article').filter({ hasText: 'Dein Platz' })).toMatchTextContent('Ueli');
      await press(page.getByRole('button', { name: 'Weiterspielen' }));

      expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 2]]);
    });

    it('should let them look at the rules but not change anything', async () => {
      await show({ ...GUEST, seats: [BEAT, { ...UELI, canSit: true }] });

      await expect.element(page.getByRole('heading', { name: 'Regeln: Hausregeln' })).toBeVisible();
      await expect.element(page.getByText('So geht es')).toBeVisible();
      expect(page.getByRole('button', { name: /Offiziell|einladen|starten/ }).elements()).toEqual([]);
      expect(page.getByRole('combobox').elements()).toEqual([]);
    });

    it('should not ask them whether they agree to changed rules', async () => {
      await show({ ...GUEST, rulesBy: 'Beat', seats: [BEAT, UELI] });

      await show({ ...GUEST, seats: [BEAT, UELI], preset: 'Published', rules: createExampleRules({ target: 500 }), rulesBy: 'Beat' });

      await expect.element(page.getByRole('heading', { name: 'Regeln: Offiziell' })).toBeVisible();
      await expect.element(page.getByRole('status')).toMatchTextContent('Wähle zuerst einen Platz.');
    });

    it('should tell them what was changed since they came as soon as they sit', async () => {
      const rules = createExampleRules({ target: 500 });
      await show({ ...GUEST, rulesBy: 'Beat', seats: [BEAT, UELI] });
      await show({ ...GUEST, seats: [BEAT, UELI], preset: 'Custom', rules, rulesBy: 'Beat' });

      await show({ seats: [ANNA, BEAT], preset: 'Custom', rules, rulesBy: 'Beat' });

      await expect.element(page.getByRole('status')).toMatchTextContent('Beat hat die Regeln geändert: Zielpunkte: 500');
    });
  });

  describe('when somebody else has changed the rules', () => {
    it.each([
      { what: 'one setting', preset: 'Custom', rules: { target: 500 }, words: 'Zielpunkte: 500 (geschrieben 50)' },
      {
        what: 'one with a long name',
        preset: 'Custom',
        rules: { sidiChance: 'InTurn' },
        words: 'Sidi sagen: nur wenn man selbst an der Reihe ist',
      },
      { what: 'a preset', preset: 'Published', rules: { target: 500, counting: 'Points', bidStep: 5 }, words: 'Offiziell' },
      { what: 'much', preset: 'Custom', rules: { target: 500, counting: 'Points', bidStep: 5 }, words: '3 Einstellungen' },
    ] as const)('should say who has changed $what, until this person is ready again', async ({ preset, rules, words }) => {
      const changed = { preset, rules: createExampleRules(rules), rulesBy: 'Beat', seats: [ANNA, TRUDI, UELI, BEAT] };
      await show({ isReady: true });

      await show({ ...changed, isReady: false });
      await expect.element(page.getByRole('status')).toMatchTextContent(`Beat hat die Regeln geändert: ${words}. Bereit?`);
      await press(page.getByRole('button', { name: 'Mit 2 KI starten' }));
      await show({ ...changed, isReady: true, waitingFor: ['Beat'] });

      await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat');
      expect(api.calls).toEqual([['getReady', 'ABC234', true, changed.rules]]);
    });

    it('should also tell somebody who was not ready yet, but not whoever did it', async () => {
      const rules = createExampleRules({ target: 500 });
      await show({});

      await show({ rules, preset: 'Custom', rulesBy: null });
      const own: string = page.getByRole('status').element().textContent;
      await show({ rules: createExampleRules(), rulesBy: 'Beat' });

      expect(own.trim()).toBe('');
      await expect.element(page.getByRole('status')).toMatchTextContent('Beat hat die Regeln geändert: Hausregeln. Bereit?');
    });
  });

  describe('when somebody new waits for the next deal', () => {
    it('should tell them when it is their turn to play', async () => {
      await show({ ...NEW, seats: [ANNA, BEAT] });

      await expect.element(page.getByRole('status')).toMatchTextContent('Ab der nächsten bist du dabei.');
      expect(page.getByRole('button', { name: /Bereit|starten|Offiziell/ }).elements()).toEqual([]);
    });

    it('should let them go on with the next deal when the round is over', async () => {
      await show({ ...NEW, canGetReady: true, seats: [ANNA, TRUDI] });

      await expect.element(page.getByRole('status')).toMatchTextContent('Die Runde ist fertig. Bereit für die nächste?');
      await press(page.getByRole('button', { name: 'Bereit' }));
      await show({ ...NEW, canGetReady: true, isReady: true, waitingFor: ['Beat'] });

      expect(api.calls).toEqual([['getReady', 'ABC234', true, createExampleRules()]]);
      await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat');
    });

    it('should let them call an AI for a player who is away', async () => {
      await show({ ...NEW, seats: [ANNA, { ...BEAT, isPresent: false, canStandIn: true }] });

      await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

      expect(api.calls).toEqual([['standIn', 'ABC234', 3]]);
    });
  });

  it('should let somebody come back who was given up', async () => {
    let back: number = 0;
    fixture.componentInstance.back.subscribe(() => back++);
    await show({ seats: [{ ...ANNA, isPresent: false }, BEAT] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Für die anderen bist du nicht da.');
    await press(page.getByRole('button', { name: 'Ich bin wieder da' }));

    expect(back).toBe(1);
  });
});
