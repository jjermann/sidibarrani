import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { HandCard } from '../api/types';
import { createExampleHandCard } from '../testing/example-factories';
import { press, reachableWidth, useScreen } from '../testing/page';
import { createRoomApiStub } from '../testing/room-api.stub';
import { HandComponent } from './hand.component';

const FINGER_PX: number = 24;
const NINE_CARDS: string[] = [6, 7, 8, 9, 10]
  .map((rank: number) => `hearts-${rank}`)
  .concat(['jack', 'queen', 'king', 'ace'].map((rank) => `clubs-${rank}`));

/** Nine cards, of which only one may be played: the answer is its place. */
function handWithOnlyPlayable(place: number): HandCard[] {
  return NINE_CARDS.map((card: string, index: number) => createExampleHandCard(card, index === place ? index : null));
}

describe('HandComponent', () => {
  let fixture: ComponentFixture<HandComponent>;
  let played: number[];
  let lifted: (string | null)[];

  async function show(hand: HandCard[]): Promise<void> {
    fixture.componentRef.setInput('hand', hand);
    await fixture.whenStable();
  }

  beforeEach(() => {
    played = [];
    lifted = [];
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(HandComponent);
    fixture.componentRef.setInput('hand', []);
    fixture.componentRef.setInput('isMyTurn', true);
    fixture.componentRef.setInput('lifted', null);
    fixture.componentInstance.played.subscribe((answer: number) => played.push(answer));
    fixture.componentInstance.lift.subscribe((card: string | null) => {
      lifted.push(card);
      fixture.componentRef.setInput('lifted', card);
    });
  });

  it.each([
    { phone: 'iPhone 15', width: 393, height: 660, place: 0 },
    { phone: 'iPhone 15', width: 393, height: 660, place: 4 },
    { phone: 'very small phone', width: 320, height: 568, place: 4 },
    { phone: 'phone on its side', width: 734, height: 343, place: 4 },
  ])('should leave card $place within reach between blocked ones on an $phone', async ({ width, height, place }) => {
    await useScreen(width, height);

    await show(handWithOnlyPlayable(place));

    expect(reachableWidth(page.getByRole('button').elements()[place]!)).toBeGreaterThanOrEqual(FINGER_PX);
  });

  it('should put down and darken what may not be played, and only as long as that says something', async () => {
    const looks = (): string[] =>
      page
        .getByRole('button')
        .elements()
        .map((card: Element) => `${getComputedStyle(card).transform} ${getComputedStyle(card.firstElementChild!).filter}`);
    const [open, blocked] = ['none none', 'matrix(1, 0, 0, 1, 0, 10) brightness(0.45)'];

    await show([createExampleHandCard('hearts-6', 0), createExampleHandCard('spades-ace', null)]);
    await expect.poll(looks).toEqual([open, blocked]);
    await show([createExampleHandCard('hearts-6', 0), createExampleHandCard('spades-ace', 1)]);
    await expect.poll(looks).toEqual([open, open]);
    fixture.componentRef.setInput('isMyTurn', false);
    await show([createExampleHandCard('hearts-6', null), createExampleHandCard('spades-ace', null)]);

    await expect.poll(looks).toEqual([open, open]);
  });

  it('should play a card only with the second tap of a finger', async () => {
    vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: false } as MediaQueryList);
    await show([createExampleHandCard('hearts-6', 0), createExampleHandCard('spades-ace', 17)]);

    await press(page.getByRole('button', { name: 'Schaufel Ass' }));
    const afterOneTap: number[] = [...played];
    await press(page.getByRole('button', { name: 'Schaufel Ass' }));

    expect(afterOneTap).toEqual([]);
    expect(played).toEqual([17]);
    expect(lifted).toEqual(['spades-ace', null]);
  });

  it('should play a card with one click of a mouse', async () => {
    vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: true } as MediaQueryList);
    await show([createExampleHandCard('hearts-6', 0)]);

    await press(page.getByRole('button', { name: 'Herz 6' }));

    expect(played).toEqual([0]);
  });
});
