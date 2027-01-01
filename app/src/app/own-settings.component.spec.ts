import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { Decks } from './cards/decks';
import { OwnSettingsComponent } from './own-settings.component';
import { Sounds } from './shared/sounds';
import { createExampleDeck } from './testing/example-factories';
import { press } from './testing/page';
import { createRoomApiStub, RoomApiStub } from './testing/room-api.stub';

describe('OwnSettingsComponent', () => {
  async function open(api: RoomApiStub = createRoomApiStub()): Promise<ComponentFixture<OwnSettingsComponent>> {
    TestBed.configureTestingModule({ providers: [api.provider] });
    const fixture: ComponentFixture<OwnSettingsComponent> = TestBed.createComponent(OwnSettingsComponent);
    await fixture.whenStable();

    return fixture;
  }

  afterEach(() => {
    localStorage.clear();
  });

  it('should switch the sounds off for this browser', async () => {
    await open();

    await press(page.getByRole('switch', { name: 'Töne' }));

    expect(TestBed.inject(Sounds).isOn()).toBe(false);
  });

  it('should name the chosen deck and lead to the others', async () => {
    let wishes: number = 0;
    const fixture = await open();
    fixture.componentInstance.lookAtDecks.subscribe(() => wishes++);

    TestBed.inject(Decks).chosen.set('swiss-hasle');
    await press(page.getByRole('button', { name: 'Kartenbild Deutschschweizer Karten' }));

    expect(wishes).toBe(1);
  });

  it('should not speak of a choice where there is only one deck', async () => {
    await open(createRoomApiStub([], [createExampleDeck()]));

    await expect.element(page.getByRole('switch', { name: 'Töne' })).toBeVisible();
    expect(page.getByRole('button').elements()).toEqual([]);
  });
});
