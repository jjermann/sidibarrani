import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { createExampleSwissDeck } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';
import { PlayingCardComponent } from './playing-card.component';

describe('PlayingCardComponent', () => {
  let fixture: ComponentFixture<PlayingCardComponent>;

  async function show(code: string | null, by: string | null = null): Promise<void> {
    fixture.componentRef.setInput('code', code);
    fixture.componentRef.setInput('by', by);
    await fixture.whenStable();
  }

  function boxOf(element: Element): number[] {
    const { x, y, width, height }: DOMRect = element.getBoundingClientRect();

    return [x, y, width, height];
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(PlayingCardComponent);
    (fixture.nativeElement as HTMLElement).style.setProperty('--card-width', '62px');
  });

  afterEach(() => {
    localStorage.clear();
  });

  it.each(['french-jass', 'french-bellot', 'swiss-hasle'])(
    'should show nothing but the picture of a card of %s, up to its edges',
    async (deck) => {
      const card: HTMLElement = fixture.nativeElement as HTMLElement;
      TestBed.inject(Decks).chosen.set(deck);

      await show('hearts-10');

      await expect.element(page.getByRole('img')).toHaveAttribute('src', `decks/${deck}/hearts-10.webp`);
      await expect.element(page.getByRole('img')).toHaveAttribute('decoding', 'sync');
      expect(boxOf(page.getByRole('img').element())).toEqual(boxOf(card));
      expect(card.querySelectorAll('*')).toHaveLength(1);
    },
  );

  it('should call a card what it is called on the chosen deck', async () => {
    await show('hearts-queen');
    await expect.element(page.getByRole('img', { name: 'Herz Dame' })).toBeInTheDocument();

    TestBed.inject(Decks).chosen.set('swiss-hasle');

    await expect.element(page.getByRole('img', { name: 'Rosen Ober' })).toBeInTheDocument();
  });

  it('should show a card of another deck as it is there', async () => {
    fixture.componentRef.setInput('deck', createExampleSwissDeck());

    await show('clubs-10');

    await expect.element(page.getByRole('img', { name: 'Eicheln Banner' })).toHaveAttribute('src', 'decks/swiss-hasle/clubs-10.webp');
    expect(TestBed.inject(Decks).current()?.key).toBe('french-jass');
  });

  it('should not tell anything about a card that lies face down', async () => {
    await show(null);

    await expect.element(page.getByRole('img', { name: 'Verdeckte Karte' })).toHaveAttribute('src', 'decks/french-jass/back.webp');
  });

  it('should say who has played it', async () => {
    await show('hearts-queen', 'Trudi');

    await expect.element(page.getByRole('img', { name: 'Herz Dame von Trudi' })).toBeInTheDocument();
  });
});
