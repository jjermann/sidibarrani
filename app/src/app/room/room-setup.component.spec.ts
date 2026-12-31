import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { RoomScreen, SeatScreen } from '../api/types';
import { Me } from '../shared/me';
import { createExampleRoom, createExampleSeat } from '../testing/example-factories';
import { press } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { RoomSetupComponent } from './room-setup.component';

const ANNA: SeatScreen = createExampleSeat({ seat: 0, place: 'Me', kind: 'Person', name: 'Anna', isMe: true });
const AI: SeatScreen = createExampleSeat({ level: 'Good', canPutAi: true, canClear: true });
const FREE: SeatScreen = createExampleSeat({ seat: 2, place: 'Partner', kind: 'Nobody', name: null, canSit: true, canPutAi: true });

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
    localStorage.removeItem('sidibarrani.name');
  });

  it('should take a free seat under the known name', async () => {
    await show({ isSeated: false, seats: [FREE] });

    await press(page.getByRole('button', { name: 'Hier sitzen' }));

    expect(api.calls).toEqual([['sit', 'ABC234', 'Anna', 2]]);
    await expect.element(page.getByRole('status')).toMatchTextContent('Wähle zuerst einen Platz.');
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
    expect(api.calls).toEqual([['getReady', 'ABC234', false]]);
  });

  it('should give the seat back when leaving', async () => {
    let left: number = 0;
    fixture.componentInstance.left.subscribe(() => left++);
    await show({ seats: [ANNA] });

    await press(page.getByRole('button', { name: 'Tisch verlassen' }));

    expect(api.calls).toEqual([['leave', 'ABC234']]);
    await expect.poll(() => left).toBe(1);
  });
});
