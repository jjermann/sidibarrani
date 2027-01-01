import { TestBed } from '@angular/core/testing';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';

describe('Decks', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it('should fetch the cards in the hand first, and all others only once those are there', async () => {
    const asked: string[] = [];
    let arrive: () => void = () => undefined;
    const arrived: Promise<void> = new Promise<void>((resolve) => {
      arrive = resolve;
    });
    vi.stubGlobal(
      'Image',
      class {
        public set src(address: string) {
          asked.push(address);
        }

        public decode(): Promise<void> {
          return arrived;
        }
      },
    );
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    const decks: Decks = TestBed.inject(Decks);
    await expect.poll(() => decks.current()).not.toBeNull();

    const fetched: Promise<void> = decks.fetchPictures(['hearts-7', 'spades-jack']);
    const atOnce: string[] = [...asked];
    arrive();
    await fetched;

    expect(atOnce).toEqual(['decks/french-jass/hearts-7.webp', 'decks/french-jass/spades-jack.webp']);
    expect(new Set(asked).size).toBe(36);
    expect(asked.length).toBe(36);
  });
});
