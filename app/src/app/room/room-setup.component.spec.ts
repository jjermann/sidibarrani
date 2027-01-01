import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { RoomScreen, SeatScreen } from '../api/types';
import { Me } from '../shared/me';
import { createExampleRoom, createExampleRules, createExampleSeat } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { RoomSetupComponent } from './room-setup.component';

const ANNA: SeatScreen = createExampleSeat({ seat: 0, place: 'Me', kind: 'Person', name: 'Anna', isMe: true });
const AI: SeatScreen = createExampleSeat({ level: 'Good', canPutAi: true, canClear: true });
const BEAT: SeatScreen = createExampleSeat({ seat: 3, place: 'Left', kind: 'Person', name: 'Beat' });
const FREE: SeatScreen = createExampleSeat({ seat: 2, place: 'Partner', kind: 'Nobody', name: null, canSit: true, canPutAi: true });

/** Somebody who has no seat, before a game and during one. */
const GUEST: Partial<RoomScreen> = { isSeated: false, canChangeRules: false, canGetReady: false };
const LATE: Partial<RoomScreen> = { ...GUEST, isPlaying: true };
/** Somebody who has taken over from an AI and waits for the next deal. */
const NEW: Partial<RoomScreen> = { isPlaying: true, canChangeRules: false, canGetReady: false };

describe('RoomSetupComponent', () => {
  let fixture: ComponentFixture<RoomSetupComponent>;
  let api: RoomApiStub;

  async function show(overrides: Partial<RoomScreen>): Promise<void> {
    fixture.componentRef.setInput('room', createExampleRoom(overrides));
    await fixture.whenStable();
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

  it('should take a free seat under the known name', async () => {
    await show({ ...GUEST, seats: [FREE] });

    await press(page.getByRole('button', { name: 'Hier sitzen' }));

    expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 2]]);
    await expect.element(page.getByRole('status')).toMatchTextContent('Wähle zuerst einen Platz.');
  });

  it.each([
    { who: 'one person', seats: [BEAT, FREE], title: 'Beat lädt dich zu Sidi Barrani ein' },
    { who: 'several', seats: [ANNA, BEAT, AI, FREE], title: 'Anna und Beat laden dich zu Sidi Barrani ein' },
  ])('should invite a guest in the name of $who', async ({ seats, title }) => {
    await show({ ...GUEST, seats: seats.map((seat) => ({ ...seat, isMe: false })) });

    await expect.element(page.getByRole('heading', { level: 1 })).toMatchTextContent(title);
  });

  it('should ask a guest for the name before they sit down', async () => {
    TestBed.inject(Me).name.set('');
    await show({ ...GUEST, seats: [FREE] });

    await press(page.getByRole('button', { name: 'Hier sitzen' }));
    const beforeTheName: unknown[] = [...api.calls];
    await userEvent.type(page.getByLabelText('Dein Name'), 'Carla');
    await press(page.getByRole('button', { name: 'Hier sitzen' }));

    expect(beforeTheName).toEqual([]);
    expect(api.calls).toEqual([['sit', 'ABC234', 'Carla', 2]]);
  });

  it('should let somebody who comes later take over from an AI', async () => {
    await show({ ...LATE, seats: [BEAT, { ...AI, canSit: true, canPutAi: false, canClear: false }] });

    await press(page.getByRole('button', { name: 'Platz übernehmen' }));

    expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 1]]);
    await expect.element(page.getByRole('status')).toMatchTextContent('Das Spiel läuft. Du kannst für eine KI übernehmen.');
    expect(page.getByRole('combobox', { name: 'Stärke der KI' }).elements()).toEqual([]);
  });

  it('should tell somebody who comes later when there is no seat left', async () => {
    await show({ ...LATE, seats: [BEAT] });

    await expect.element(page.getByRole('status')).toMatchTextContent('alle Plätze sind besetzt');
    expect(page.getByLabelText('Dein Name').elements()).toEqual([]);
  });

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
    const changed = { preset, rules: createExampleRules(rules), rulesChangedBy: 'Beat' };
    await show({ isReady: true });

    await show({ ...changed, isReady: false });
    await expect.element(page.getByRole('status')).toMatchTextContent(`Beat hat die Regeln geändert: ${words}. Bereit?`);
    await press(page.getByRole('button', { name: 'Bereit' }));
    await show({ ...changed, isReady: true, waitingFor: ['Beat'] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat');
    expect(api.calls).toEqual([['getReady', 'ABC234', true, changed.rules]]);
  });

  it('should also tell somebody who was not ready yet, but not whoever did it', async () => {
    const rules = createExampleRules({ target: 500 });
    await show({ waitingFor: ['Beat'] });

    await show({ rules, preset: 'Custom', rulesChangedBy: null, waitingFor: ['Beat'] });
    await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat');
    await show({ rules: createExampleRules(), rulesChangedBy: 'Beat', waitingFor: ['Beat'] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Beat hat die Regeln geändert: Hausregeln. Bereit?');
  });

  it('should tell somebody who has taken over during a round when it is their turn to play', async () => {
    await show({ ...NEW, seats: [ANNA, BEAT] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Ab der nächsten bist du dabei.');
    expect(page.getByRole('button', { name: 'Bereit' }).elements()).toEqual([]);
    expect(page.getByRole('button', { name: 'Offiziell' }).elements()).toEqual([]);
  });

  it('should let somebody new go on with the next deal when the round is over', async () => {
    await show({ ...NEW, canGetReady: true, seats: [ANNA, AI] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Die Runde ist fertig. Bereit für die nächste?');
    await press(page.getByRole('button', { name: 'Bereit' }));
    await show({ ...NEW, canGetReady: true, isReady: true, waitingFor: ['Beat'] });

    expect(api.calls).toEqual([['getReady', 'ABC234', true, createExampleRules()]]);
    await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat');
  });

  it('should let somebody new call an AI for a player who is away', async () => {
    await show({ ...NEW, seats: [ANNA, { ...BEAT, isPresent: false, canStandIn: true }] });

    await press(page.getByRole('button', { name: 'KI einspringen lassen' }));

    expect(api.calls).toEqual([['standIn', 'ABC234', 3]]);
  });

  it('should show somebody who has left the running game which seat was theirs', async () => {
    const taken: SeatScreen = { ...AI, canSit: true, canPutAi: false, canClear: false };
    await show({ ...LATE, seats: [taken, { ...taken, seat: 3, place: 'Left', name: 'Ueli', isLeftByMe: true }] });

    await expect.element(page.getByRole('article').filter({ hasText: 'Dein Platz' })).toMatchTextContent('Ueli');
    await press(page.getByRole('button', { name: 'Weiterspielen' }));

    expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 3]]);
  });

  it('should not ask a guest whether they agree to changed rules', async () => {
    await show({ ...GUEST, seats: [BEAT, FREE] });

    await show({ ...GUEST, seats: [BEAT, FREE], preset: 'Published', rules: createExampleRules({ target: 500 }), rulesChangedBy: 'Beat' });

    await expect.element(page.getByRole('heading', { name: 'Regeln: Offiziell' })).toBeVisible();
    await expect.element(page.getByRole('status')).toMatchTextContent('Wähle zuerst einen Platz.');
  });

  it('should tell a guest who sits down what was changed since they came', async () => {
    const rules = createExampleRules({ target: 500 });
    await show({ ...GUEST, seats: [BEAT, FREE] });
    await show({ ...GUEST, seats: [BEAT, FREE], preset: 'Custom', rules, rulesChangedBy: 'Beat' });

    await show({ seats: [ANNA, BEAT], preset: 'Custom', rules, rulesChangedBy: 'Beat' });

    await expect.element(page.getByRole('status')).toMatchTextContent('Beat hat die Regeln geändert: Zielpunkte: 500');
  });

  it('should let somebody come back who was given up', async () => {
    let back: number = 0;
    fixture.componentInstance.back.subscribe(() => back++);
    await show({ seats: [{ ...ANNA, isPresent: false }, BEAT] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Für die anderen bist du nicht da.');
    await press(page.getByRole('button', { name: 'Ich bin wieder da' }));

    expect(back).toBe(1);
  });

  it('should seat an AI that plays as well as it can', async () => {
    await show({ hasFreeSeat: true, seats: [ANNA, FREE] });

    await press(page.getByRole('button', { name: '+ KI', exact: true }));

    expect(api.calls).toEqual([['putAi', 'ABC234', 2, 'Strong']]);
  });

  it('should fill the table and set an AI up', async () => {
    await show({ hasFreeSeat: true, seats: [ANNA, AI, FREE] });

    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Stärke der KI' }), 'Stark');
    await press(page.getByRole('button', { name: 'Trudi vom Tisch nehmen' }));
    await press(page.getByRole('button', { name: 'Freie Plätze mit KI füllen' }));

    expect(api.calls).toEqual([
      ['putAi', 'ABC234', 1, 'Strong'],
      ['clearSeat', 'ABC234', 1],
      ['fillWithAi', 'ABC234'],
    ]);
    await expect.element(page.getByRole('status')).toMatchTextContent('Es fehlen noch Mitspieler.');
  });

  it('should say who is not ready yet', async () => {
    await show({ isReady: true, waitingFor: ['Beat', 'Carla'] });

    await expect.element(page.getByRole('status')).toMatchTextContent('Warten auf Beat, Carla');
    await press(page.getByRole('button', { name: 'Doch nicht bereit' }));
    expect(api.calls).toEqual([['getReady', 'ABC234', false, createExampleRules()]]);
  });

  it('should let somebody who was only looking go without a word to the server', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    await show({ ...GUEST, seats: [BEAT, FREE] });

    await press(page.getByRole('button', { name: 'Zurück zur Lobby' }));

    expect(left).toBe(1);
    expect(api.calls).toEqual([]);
  });

  it('should give the seat back when leaving', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    await show({ seats: [ANNA] });

    await press(page.getByRole('button', { name: 'Tisch verlassen' }));

    expect(api.calls).toEqual([['leave', 'ABC234']]);
    await expect.poll(() => left).toBe(1);
  });

  it('should stay when the seat could not be given back', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    api.refused.add('leave');
    await show({ seats: [ANNA] });

    await press(page.getByRole('button', { name: 'Tisch verlassen' }));
    await fixture.whenStable();

    expect(api.calls).toEqual([['leave', 'ABC234']]);
    expect(left).toBe(0);
  });
});
