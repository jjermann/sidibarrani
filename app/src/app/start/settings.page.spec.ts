import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { page, userEvent } from 'vitest/browser';
import { Line } from '../api/line';
import { Me } from '../shared/me';
import { press } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { SettingsPage } from './settings.page';

describe('SettingsPage', () => {
  let visited: unknown[];

  async function open(): Promise<void> {
    await TestBed.createComponent(SettingsPage).whenStable();
  }

  beforeEach(() => {
    visited = [];
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider, provideRouter([])] });
    vi.spyOn(TestBed.inject(Router), 'navigate').mockImplementation((commands) => {
      visited.push(commands);

      return Promise.resolve(true);
    });
  });

  afterEach(() => {
    vi.restoreAllMocks();
    localStorage.clear();
  });

  it('should show what is for this person, and how every new game begins, each in a box of its own', async () => {
    await open();

    await expect.element(page.getByRole('heading', { level: 1 })).toMatchTextContent('Einstellungen');
    expect(
      page
        .getByRole('heading', { level: 2 })
        .elements()
        .map((title: Element) => title.textContent.trim()),
    ).toEqual(['Nur für dich', 'So beginnt jedes neue Spiel']);
  });

  it('should have the name changed', async () => {
    TestBed.inject(Me).name.set('Anna');
    await open();

    await userEvent.fill(page.getByLabelText('Dein Name'), 'Annegret');

    expect(TestBed.inject(Me).name()).toBe('Annegret');
  });

  it('should have the decks to choose from', async () => {
    await open();

    await press(page.getByRole('button', { name: 'Kartenbild Französische Jasskarten' }));
    await press(page.getByRole('button', { name: 'Pokerkarten' }));
    await press(page.getByRole('button', { name: 'Schliessen' }));

    await expect.element(page.getByRole('button', { name: 'Kartenbild Pokerkarten' })).toBeVisible();
  });

  it('should not ask for a name in the half for playing alone', async () => {
    Object.assign(TestBed.inject(Line), { isShared: false });
    await open();

    await expect.element(page.getByRole('switch', { name: 'Ton' })).toBeVisible();
    expect(page.getByLabelText('Dein Name').elements()).toEqual([]);
  });

  it('should lead back to the start page', async () => {
    await open();

    await press(page.getByRole('button', { name: 'Zur Startseite' }));

    expect(visited).toEqual([['/']]);
  });
});
