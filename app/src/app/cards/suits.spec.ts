import { TestBed } from '@angular/core/testing';
import { Deck } from '../api/types';
import { createExampleDeck } from '../testing/example-factories';
import { createRoomApiStub } from '../testing/room-api.stub';
import { Decks } from './decks';
import { Suits } from './suits';

describe('Suits', () => {
  /** Comes back with the same browser to a server with these decks; with none, it does not answer. */
  function comeBack(decks: Deck[]): Suits {
    TestBed.tick();
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [createRoomApiStub([], decks).provider] });

    return TestBed.inject(Suits);
  }

  beforeEach(async () => {
    TestBed.configureTestingModule({ providers: [createRoomApiStub().provider] });
    TestBed.inject(Decks).chosen.set('swiss-hasle');
    await vi.waitUntil(() => TestBed.inject(Decks).current()?.key === 'swiss-hasle');
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('should have the names of the chosen deck at once the next time, before the server has answered', () => {
    const suits: Suits = comeBack([]);

    expect(suits.names().types.Hearts).toBe('Rosen');
  });

  it('should have those of the default when the chosen deck is gone', async () => {
    const suits: Suits = comeBack([createExampleDeck()]);

    await expect.poll(() => suits.names().types.Hearts).toBe('Herz');
  });
});
