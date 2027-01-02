import { TestBed } from '@angular/core/testing';
import { cdp } from 'vitest/browser';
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
    expect(new Set(asked).size).toBe(37);
    expect(asked.length).toBe(37);
  });

  it('should not go on with a deck that somebody has only tried', async () => {
    const asked: string[] = [];
    vi.stubGlobal(
      'Image',
      class {
        public set src(address: string) {
          asked.push(address);
        }

        public decode(): Promise<void> {
          return Promise.resolve();
        }
      },
    );
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    const decks: Decks = TestBed.inject(Decks);
    await expect.poll(() => decks.current()).not.toBeNull();

    decks.chosen.set('swiss-hasle');
    const tried: Promise<void> = decks.fetchPictures(['hearts-7']);
    decks.chosen.set('french-jass');
    await tried;

    expect(asked).toEqual(['decks/swiss-hasle/hearts-7.webp']);
  });

  it('should hold all pictures, or the browser clears them away and a card is white until its picture has come again', async () => {
    const pictures: WeakRef<object>[] = [];
    vi.stubGlobal(
      'Image',
      class {
        public src: string = '';

        public constructor() {
          pictures.push(new WeakRef(this));
        }

        public decode(): Promise<void> {
          return Promise.resolve();
        }
      },
    );
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    const decks: Decks = TestBed.inject(Decks);
    await expect.poll(() => decks.current()).not.toBeNull();

    await decks.fetchPictures([]);
    await cdp().send('HeapProfiler.collectGarbage');

    expect(pictures.filter((picture) => picture.deref() !== undefined).length).toBe(37);
  });
});
