import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { page, userEvent } from 'vitest/browser';
import { Line } from '../api/line';
import { Me } from '../shared/me';
import { lowerScreen, press, useScreen } from '../testing/page';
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

  it('should only scroll where something one sees does not fit, and not for the empty space at the end', async () => {
    await open();
    await useScreen(1280, 800);

    const { scrolling, cutOff } = await lowerScreen(page.getByRole('main').element(), 800, 500);

    expect(scrolling).toEqual(cutOff);
    expect(cutOff).toContain(500);
    expect(cutOff).not.toContain(800);
  });

  it('should have no scroll bar of its own beside a page that lies over it', async () => {
    const canScroll = (): boolean => getComputedStyle(document.documentElement).overflowY !== 'hidden';
    await open();
    await useScreen(1280, 500);
    const before: boolean = canScroll();

    await press(page.getByRole('button', { name: 'Regeln anpassen' }));
    const meanwhile: boolean = canScroll();
    await press(page.getByRole('button', { name: 'Zurück' }));

    expect([before, meanwhile, canScroll()]).toEqual([true, false, true]);
  });

  it('should show all decks without scrolling in a low window, because no hand lies below them', async () => {
    await open();
    await useScreen(1230, 585);

    await press(page.getByRole('button', { name: 'Kartenbild Französische Jasskarten' }));

    await expect.element(page.getByRole('button', { name: 'Schliessen' })).toBeVisible();
    const sheet: Element = page.getByRole('dialog', { name: 'Kartenbild' }).element();
    expect(sheet.scrollHeight).toBe(sheet.clientHeight);
  });

  it('should lead back to the start page', async () => {
    await open();

    await press(page.getByRole('button', { name: 'Zur Startseite' }));

    expect(visited).toEqual([['/']]);
  });
});
