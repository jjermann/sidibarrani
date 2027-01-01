import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { page, userEvent } from 'vitest/browser';
import { Me } from '../shared/me';
import { EventSourceStub, stubEventSource } from '../testing/event-source.stub';
import { createExampleRoom } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { LobbyPage } from './lobby.page';

describe('LobbyPage', () => {
  let fixture: ComponentFixture<LobbyPage>;
  let api: RoomApiStub;
  let streams: EventSourceStub[];
  let visited: unknown[];

  /** The lobby as it looks to somebody who sat at this table last. */
  async function comeBackFrom(code: string): Promise<void> {
    TestBed.inject(Me).table.set(code);
    fixture.destroy();
    fixture = TestBed.createComponent(LobbyPage);
    await fixture.whenStable();
  }

  beforeEach(async () => {
    streams = stubEventSource();
    visited = [];
    api = createRoomApiStub([createExampleRoom(), createExampleRoom({ code: 'LEFT23', isSeated: false })]);
    TestBed.configureTestingModule({ providers: [api.provider, provideRouter([])] });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockImplementation((commands) => {
      visited.push(commands);

      return Promise.resolve(true);
    });
    fixture = TestBed.createComponent(LobbyPage);
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should lead straight into a game against AIs', async () => {
    TestBed.inject(Me).name.set(' Anna ');

    await press(page.getByRole('button', { name: /Allein gegen KI/ }));

    await expect.poll(() => visited).toEqual([['/tisch', 'NEW234']]);
    expect(api.calls).toEqual([['playAlone', 'Anna']]);
  });

  it('should also play alone at the pace this person is used to', async () => {
    TestBed.inject(Me).name.set('Anna');
    TestBed.inject(Me).pace.set({ speed: 'Slow', clearByHand: true });

    await press(page.getByRole('button', { name: /Allein gegen KI/ }));

    await expect.poll(() => visited).toEqual([['/tisch', 'NEW234']]);
    expect(api.calls).toEqual([
      ['playAlone', 'Anna'],
      ['changePace', 'NEW234', { speed: 'Slow', clearByHand: true }],
    ]);
  });

  it('should open a table for friends at the pace this person is used to', async () => {
    TestBed.inject(Me).name.set('Anna');
    TestBed.inject(Me).pace.set({ speed: 'Fast', clearByHand: false });

    await press(page.getByRole('button', { name: /Tisch für Freunde/ }));

    await expect.poll(() => visited).toEqual([['/tisch', 'NEW234']]);
    expect(api.calls).toEqual([
      ['openRoom', true],
      ['sit', 'NEW234', 'Anna', 0],
      ['changePace', 'NEW234', { speed: 'Fast', clearByHand: false }],
    ]);
  });

  it('should play under the name that was typed', async () => {
    await userEvent.fill(page.getByLabelText('Dein Name'), 'Beat');

    await press(page.getByRole('button', { name: /Allein gegen KI/ }));

    expect(api.calls).toEqual([['playAlone', 'Beat']]);
  });

  it('should lead to the field for the name when there is none', async () => {
    await press(page.getByRole('button', { name: /Allein gegen KI/ }));

    await expect.element(page.getByRole('alert')).toMatchTextContent('Wie heisst du?');
    await expect.element(page.getByLabelText('Dein Name')).toHaveFocus();
    expect(api.calls).toEqual([]);
  });

  it('should not go to the field again on a later visit, once there is a name', async () => {
    await press(page.getByRole('button', { name: /Allein gegen KI/ }));
    TestBed.inject(Me).name.set('Anna');

    await comeBackFrom('');

    await expect.element(page.getByLabelText('Dein Name')).toHaveValue('Anna');
    expect(document.activeElement).toBe(document.body);
  });

  it('should lead back to the table where the own seat still waits', async () => {
    await comeBackFrom('ABC234');

    await press(page.getByRole('button', { name: /Weiterspielen/ }));

    expect(visited).toEqual([['/tisch', 'ABC234']]);
  });

  it.each([
    { why: 'the table is gone', code: 'GONE23' },
    { why: 'the seat is somebody else’s', code: 'LEFT23' },
  ])('should offer no way back when $why', async ({ code }) => {
    await comeBackFrom(code);

    await expect.element(page.getByRole('button', { name: /Allein gegen KI/ })).toHaveClass('primary');
    expect(page.getByRole('button', { name: /Weiterspielen/ }).elements()).toEqual([]);
  });

  it('should list the open tables as they come', async () => {
    await expect.element(page.getByText('Im Moment ist kein Tisch offen.')).toBeVisible();

    streams[0]!.send([
      { code: 'ABC234', names: ['Beat', 'Carla'], freeSeats: 2, isPlaying: false },
      { code: 'DEF567', names: ['Dario'], freeSeats: 0, isPlaying: true },
    ]);

    await expect.element(page.getByRole('button', { name: /Beat, Carla\s*Freie Plätze: 2/ })).toBeVisible();
    await press(page.getByRole('button', { name: /Dario\s*Spiel läuft/ }));
    expect(visited).toEqual([['/tisch', 'DEF567']]);
  });
});
