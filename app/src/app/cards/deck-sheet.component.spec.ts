import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page, userEvent } from 'vitest/browser';
import { press, useScreen } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { DeckSheetComponent } from './deck-sheet.component';
import { Decks } from './decks';

describe('DeckSheetComponent', () => {
  let fixture: ComponentFixture<DeckSheetComponent>;

  function sheet(): HTMLElement {
    return fixture.nativeElement as HTMLElement;
  }

  /** What one sees of a deck: the corners of its four cards. */
  function cornersOf(deck: string): string {
    const corners = page.getByRole('button', { name: deck }).element().querySelectorAll<HTMLElement>('.corner');

    return [...corners].map((corner) => corner.innerText.trim()).join(' ');
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(DeckSheetComponent);
    await fixture.whenStable();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should load no picture before somebody wants to see the decks', async () => {
    const before: number = sheet().querySelectorAll('img').length;

    fixture.componentInstance.show();

    await expect.poll(() => sheet().querySelectorAll('img').length).toBe(12);
    expect(before).toBe(0);
  });

  it('should show every deck with its own cards, symbols and letters', async () => {
    fixture.componentInstance.show();

    await expect.element(page.getByRole('button', { name: 'Deutschschweizer Karten' })).toBeVisible();
    expect(cornersOf('Französische Jasskarten')).toBe('10 K D B');
    expect(cornersOf('Pokerkarten')).toBe('10 K D B');
    expect(cornersOf('Deutschschweizer Karten')).toBe('10 K O U');
  });

  it('should take the touched deck at once and stay open, until it is closed', async () => {
    fixture.componentInstance.show();

    await press(page.getByRole('button', { name: 'Pokerkarten' }));
    await press(page.getByRole('button', { name: 'Deutschschweizer Karten' }));

    await expect.element(page.getByRole('button', { name: 'Deutschschweizer Karten' })).toHaveAttribute('aria-pressed', 'true');
    await expect.element(page.getByRole('button', { name: 'Pokerkarten' })).toHaveAttribute('aria-pressed', 'false');
    expect(TestBed.inject(Decks).current()?.key).toBe('swiss-hasle');
    await press(page.getByRole('button', { name: 'Schliessen' }));
    await expect.poll(() => sheet().matches(':popover-open')).toBe(false);
  });

  it('should lead keys and screen readers into it, and close with Escape', async () => {
    fixture.componentInstance.show();

    await expect.element(page.getByRole('dialog', { name: 'Kartenbild' })).toHaveFocus();
    await userEvent.keyboard('{Tab}');
    await expect.element(page.getByRole('button', { name: 'Französische Jasskarten' })).toHaveFocus();
    await userEvent.keyboard('{Escape}');

    await expect.poll(() => sheet().matches(':popover-open')).toBe(false);
  });

  it.each([
    { screen: 'a phone', width: 390, height: 844, hand: 145 },
    { screen: 'a very small phone', width: 320, height: 568, hand: 129 },
    { screen: 'a phone on its side', width: 844, height: 390, hand: 115 },
  ])('should leave the own hand free on $screen', async ({ width, height, hand }) => {
    await useScreen(width, height);

    fixture.componentInstance.show();
    await expect.element(page.getByRole('button', { name: 'Schliessen' })).toBeVisible();

    const box: DOMRect = sheet().getBoundingClientRect();
    expect(box.top).toBeGreaterThanOrEqual(0);
    expect(box.bottom).toBeLessThanOrEqual(height - hand);
  });
});
