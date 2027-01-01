import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Deck, DeckSuits, GameType } from '../api/types';
import { createExampleDeck, createExampleSwissDeck } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';
import { TypeIconComponent } from './type-icon.component';

const RED: string = 'rgb(200, 16, 46)';
const INK: string = 'rgb(29, 35, 32)';
const SUITS: GameType[] = ['Hearts', 'Spades', 'Diamonds', 'Clubs'];
/** In the corner of a card a symbol has so many pixels, in the size of a phone that is not dense. */
const SMALLEST_PX: number = 14;
const FIELD: number = 32;
/** Where an arrow is either narrow, at its tip, or as wide as its shaft. */
const NEAR_THE_EDGE: number = 5;

describe('TypeIconComponent', () => {
  let fixture: ComponentFixture<TypeIconComponent>;

  /** The shapes of a game type, as on the given deck, or else on the chosen one. */
  async function draw(type: GameType, deck: Deck | null = null): Promise<SVGPathElement[]> {
    fixture.componentRef.setInput('type', type);
    fixture.componentRef.setInput('deck', deck);
    await fixture.whenStable();

    return shapes();
  }

  /** Which pixels a symbol covers at its smallest. */
  function outlineOf(drawn: SVGPathElement[]): boolean[] {
    const middleOf = (pixel: number): number => ((pixel + 0.5) * FIELD) / SMALLEST_PX;

    return Array.from({ length: SMALLEST_PX ** 2 }, (_, index) => {
      const point: DOMPoint = new DOMPoint(middleOf(index % SMALLEST_PX), middleOf(Math.floor(index / SMALLEST_PX)));

      return drawn.some((shape) => shape.isPointInFill(point));
    });
  }

  /** In how many of these pixels those two suits differ that are most alike. */
  async function smallestDifference(suits: DeckSuits): Promise<number> {
    const outlines: boolean[][] = [];

    for (const type of SUITS) {
      outlines.push(outlineOf(await draw(type, createExampleDeck({ suits }))));
    }

    return Math.min(
      ...outlines.flatMap((one, index) =>
        outlines.slice(index + 1).map((other) => one.filter((isCovered, pixel) => isCovered !== other[pixel]).length),
      ),
    );
  }

  function shapes(): SVGPathElement[] {
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('path')];
  }

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    fixture = TestBed.createComponent(TypeIconComponent);
  });

  afterEach(() => {
    localStorage.clear();
  });

  it.each<{ type: GameType; colour: string }>([
    { type: 'Hearts', colour: RED },
    { type: 'Diamonds', colour: RED },
    { type: 'Spades', colour: INK },
    { type: 'Clubs', colour: INK },
    { type: 'Obenabe', colour: INK },
  ])('should draw $type in $colour on a French deck', async ({ type, colour }) => {
    const drawn: SVGPathElement[] = await draw(type);

    expect(drawn.map((shape) => getComputedStyle(shape).fill)).toEqual([colour]);
  });

  it.each(SUITS)('should give everything bright in the Swiss %s a dark edge, so that it is not lost on paper', async (type) => {
    const bright: SVGPathElement[] = (await draw(type, createExampleSwissDeck())).filter(
      (shape) => ![RED, INK].includes(getComputedStyle(shape).fill),
    );

    expect(bright.length).toBeGreaterThan(0);
    expect(bright.every((shape) => getComputedStyle(shape).stroke === INK)).toBe(true);
  });

  it('should draw Swiss suits that can be told apart without their colours, better than spades from clubs', async () => {
    const french: number = await smallestDifference('French');
    const swiss: number = await smallestDifference('Swiss');

    expect(french).toBeGreaterThan(0);
    expect(swiss).toBeGreaterThan(french);
  });

  it.each([
    { type: 'Obenabe', way: 'down', isDown: true },
    { type: 'Undenufe', way: 'up', isDown: false },
  ] as const)('should point $way for $type, as the name says', async ({ type, isDown }) => {
    const [arrow]: SVGPathElement[] = await draw(type);
    const widthAt = (y: number): number =>
      Array.from({ length: FIELD }, (_, x) => arrow!.isPointInFill(new DOMPoint(x + 0.5, y))).filter((isCovered) => isCovered).length;

    expect(widthAt(FIELD - NEAR_THE_EDGE) < widthAt(NEAR_THE_EDGE)).toBe(isDown);
  });

  it('should be drawn anew as soon as another deck is chosen', async () => {
    const heart: string | null = (await draw('Hearts'))[0]!.getAttribute('d');

    TestBed.inject(Decks).chosen.set('swiss-hasle');

    await expect.poll(() => shapes()[0]?.getAttribute('d')).not.toBe(heart);
  });
});
