import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { createExampleSwissDeck } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';
import { PlayingCardComponent } from './playing-card.component';

const READABLE_PX: number = 16;
const RED: string = 'rgb(200, 16, 46)';
const INK: string = 'rgb(29, 35, 32)';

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
    { deck: 'french-jass', code: 'hearts-10', rank: '10', colour: RED },
    { deck: 'french-jass', code: 'clubs-jack', rank: 'B', colour: INK },
    { deck: 'french-bellot', code: 'spades-queen', rank: 'D', colour: INK },
    { deck: 'swiss-hasle', code: 'hearts-10', rank: '10', colour: INK },
    { deck: 'swiss-hasle', code: 'hearts-jack', rank: 'U', colour: INK },
    { deck: 'swiss-hasle', code: 'diamonds-queen', rank: 'O', colour: INK },
  ])('should write $rank large into the corner of $code of $deck', async ({ deck, code, rank, colour }) => {
    TestBed.inject(Decks).chosen.set(deck);

    await show(code);

    await expect.poll(() => corner()?.innerText.trim()).toBe(rank);
    expect(parseFloat(getComputedStyle(corner()!).fontSize)).toBeGreaterThanOrEqual(READABLE_PX);
    expect(getComputedStyle(corner()!).color).toBe(colour);
  });

  it('should call a card what it is called on the chosen deck', async () => {
    await show('hearts-queen');
    await expect.element(page.getByRole('img', { name: 'Herz Dame' })).toBeInTheDocument();

    TestBed.inject(Decks).chosen.set('swiss-hasle');

    await expect.element(page.getByRole('img', { name: 'Rosen Ober' })).toBeInTheDocument();
  });

  it('should show a card of another deck as it is there', async () => {
    fixture.componentRef.setInput('deck', createExampleSwissDeck());

    await show('clubs-10');

    await expect.element(page.getByRole('img', { name: 'Eicheln Banner' })).toHaveAttribute('src', '/decks/swiss-hasle/clubs-10.webp');
    expect(TestBed.inject(Decks).current()?.key).toBe('french-jass');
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
