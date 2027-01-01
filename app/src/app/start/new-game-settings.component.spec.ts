import { TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { RoomApi } from '../api/room-api';
import { Me } from '../shared/me';
import { createExampleRules } from '../testing/example-factories';
import { press, settle } from '../testing/page';
import { createRoomApiStub, RoomApiStub } from '../testing/room-api.stub';
import { NewGameSettingsComponent } from './new-game-settings.component';

describe('NewGameSettingsComponent', () => {
  let api: RoomApiStub;
  let me: Me;

  /** The settings of somebody whose browser remembers what has been noted in `me` before. */
  async function open(): Promise<void> {
    await TestBed.createComponent(NewGameSettingsComponent).whenStable();
  }

  beforeEach(() => {
    api = createRoomApiStub();
    TestBed.configureTestingModule({ providers: [api.provider] });
    me = TestBed.inject(Me);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('should set how well all AIs play', async () => {
    await open();

    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Stärke der KI' }), 'Gut');

    expect(me.levels()).toEqual(['Good', 'Good', 'Good', 'Good']);
  });

  it('should say that the AIs differ where that was chosen once, until they are all the same', async () => {
    const level = page.getByRole('combobox', { name: 'Stärke der KI' });
    me.levels.set(['Strong', 'Strong', 'Beginner', 'Strong']);
    await open();
    await expect.element(level).toHaveDisplayValue('Verschieden');

    await userEvent.selectOptions(level, 'Stark');

    await expect.element(level).toHaveDisplayValue('Stark');
    expect(me.levels()).toEqual(['Strong', 'Strong', 'Strong', 'Strong']);
    expect(level.getByRole('option', { name: 'Verschieden' }).elements()).toEqual([]);
  });

  it('should take other rules with one touch, and keep the own ones for the way back', async () => {
    const own = createExampleRules({ bidStep: 5 });
    me.rules.set({ preset: 'Custom', rules: own });
    await open();

    await press(page.getByRole('button', { name: 'Offiziell' }));
    await expect.element(page.getByRole('button', { name: 'Offiziell', pressed: true })).toBeVisible();
    const meanwhile = me.rules();
    await press(page.getByRole('button', { name: 'Eigene' }));

    await expect.element(page.getByRole('button', { name: 'Eigene', pressed: true })).toBeVisible();
    expect(meanwhile).toEqual({ preset: 'Published', rules: own });
    expect(me.rules()).toEqual({ preset: 'Custom', rules: own });
  });

  it('should take what the server makes of a change, because something else may have to give way', async () => {
    const rules = createExampleRules({ bidStep: 5, noTrumpGames: false });
    vi.spyOn(TestBed.inject(RoomApi), 'checkRules').mockResolvedValue({ preset: 'Custom', rules });
    await open();
    await press(page.getByRole('button', { name: 'Regeln anpassen' }));

    await userEvent.selectOptions(page.getByRole('combobox', { name: 'Schritte beim Bieten' }), '5');

    await expect.element(page.getByRole('switch', { name: 'Obenabe und Undenufe' })).not.toBeChecked();
    expect(me.rules()).toEqual({ preset: 'Custom', rules });
  });

  it('should leave everything as it is when a change is not possible', async () => {
    api.refused.add('checkRules');
    await open();

    await press(page.getByRole('button', { name: 'Offiziell' }));
    await settle();

    expect(api.calls.length).toBe(1);
    await expect.element(page.getByRole('button', { name: 'Hausregeln', pressed: true })).toBeVisible();
    expect(me.rules()).toEqual({ preset: 'House', rules: null });
  });
});
