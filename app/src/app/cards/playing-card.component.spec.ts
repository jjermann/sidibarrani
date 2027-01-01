import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';
import { PlayingCardComponent } from './playing-card.component';

const READABLE_PX: number = 16;

describe('PlayingCardComponent', () => {
  let fixture: ComponentFixture<PlayingCardComponent>;

  async function show(code: string | null, by: string | null = null): Promise<void> {
    fixture.componentRef.setInput('code', code);
    fixture.componentRef.setInput('by', by);
    await fixture.whenStable();
  }

  function corner(): HTMLElement | null {
    return (fixture.nativeElement as HTMLElement).querySelector('.corner');
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(PlayingCardComponent);
    (fixture.nativeElement as HTMLElement).style.setProperty('--card-width', '62px');
  });

  afterEach(() => {
    localStorage.clear();
  });

  it.each([
    { code: 'hearts-10', rank: '10' },
    { code: 'clubs-jack', rank: 'B' },
    { code: 'spades-queen', rank: 'D' },
  ])('should write $rank large into the corner of $code where the picture has it too small', async ({ code, rank }) => {
    await show(code);

    await expect.poll(() => corner()?.innerText.trim()).toBe(rank);
    expect(parseFloat(getComputedStyle(corner()!).fontSize)).toBeGreaterThanOrEqual(READABLE_PX);
  });

  it('should leave a deck alone that can be read', async () => {
    TestBed.inject(Decks).chosen.set('french-bellot');

    await show('hearts-10');

    await expect.element(page.getByRole('img', { name: 'Herz 10' })).toBeInTheDocument();
    expect(corner()).toBeNull();
  });

  it('should not tell anything about a card that lies face down', async () => {
    await show(null);

    await expect.element(page.getByRole('img', { name: 'Verdeckte Karte' })).toBeInTheDocument();
    expect(corner()).toBeNull();
  });

  it('should say who has played it', async () => {
    await show('hearts-queen', 'Trudi');

    await expect.element(page.getByRole('img', { name: 'Herz Dame von Trudi' })).toBeInTheDocument();
  });
});
