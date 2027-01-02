import { Pace, ResultScreen, RoomScreen, TableScreen } from '../api/types';
import { CardNames } from '../cards/card-names';
import {
  createExampleContract,
  createExampleCount,
  createExampleBid,
  createExamplePace,
  createExamplePlay,
  createExampleResult,
  createExampleRoom,
  createExampleRoomWith,
  createExampleTable,
  createExampleTrick,
} from '../testing/example-factories';
import { CARD_NAMES } from '../texts/texts';
import { aidOf, announcementOf, sentencesOf, soundsOf, visitsOf } from './news';

const OTHERS_TURN: Partial<TableScreen> = { isMyTurn: false };
const FRENCH: CardNames = CARD_NAMES.French;
const SWISS: CardNames = CARD_NAMES.Swiss;

function roomWith(table: TableScreen): RoomScreen {
  return createExampleRoom({ table });
}

describe('announcementOf', () => {
  it('should name whoever has just called a Sidi', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract() });
    const after: TableScreen = createExampleTable({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });

    expect(announcementOf(before, after)).toEqual({ by: 'Left', call: 'Sidi' });
  });

  it('should announce a Barrani on top of a Sidi', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });
    const after: TableScreen = createExamplePlay({ contract: createExampleContract({ doubled: 'SidiAndBarrani', doubledBy: 'Right' }) });

    expect(announcementOf(before, after)).toEqual({ by: 'Right', call: 'SidiAndBarrani' });
  });

  it('should say what is played when the bidding is over', () => {
    const before: TableScreen = createExampleTable({ contract: createExampleContract() });

    expect(announcementOf(before, createExamplePlay())).toEqual({ by: 'Right', call: null });
  });

  it('should stay silent when a called Sidi is only still there', () => {
    const doubled: TableScreen = createExamplePlay({ contract: createExampleContract({ doubled: 'Sidi', doubledBy: 'Left' }) });

    expect(announcementOf(doubled, { ...doubled, moment: 2 })).toBeNull();
  });
});

describe('visitsOf', () => {
  const WITH_BEAT: RoomScreen = createExampleRoomWith('Left', { isFree: false, name: 'Beat' }, { isPlaying: true });
  const WITHOUT: RoomScreen = createExampleRoom({ isPlaying: true });

  it.each([
    { what: 'somebody who sits down', before: WITHOUT, after: WITH_BEAT, words: ['Beat kommt dazu'] },
    { what: 'somebody who goes', before: WITH_BEAT, after: WITHOUT, words: ['Beat ist gegangen, eine KI spielt weiter'] },
    { what: 'somebody who goes after the game', before: WITH_BEAT, after: { ...WITHOUT, isPlaying: false }, words: ['Beat ist gegangen'] },
    {
      what: 'one person in the place of another',
      before: WITH_BEAT,
      after: createExampleRoomWith('Left', { isFree: false, name: 'Dora' }, { isPlaying: true }),
      words: ['Beat ist gegangen, eine KI spielt weiter', 'Dora kommt dazu'],
    },
    {
      what: 'a second person of the same name',
      before: WITH_BEAT,
      after: {
        ...WITH_BEAT,
        seats: WITH_BEAT.seats.map((seat) => (seat.place === 'Right' ? { ...seat, isFree: false, name: 'Beat' } : seat)),
      },
      words: ['Beat kommt dazu'],
    },
    {
      what: 'nobody who only changes the seat',
      before: { ...WITH_BEAT, isPlaying: false },
      after: createExampleRoomWith('Right', { isFree: false, name: 'Beat' }),
      words: [],
    },
    {
      what: 'nobody',
      before: WITH_BEAT,
      after: createExampleRoomWith('Left', { isFree: false, name: 'Beat', isPresent: false }),
      words: [],
    },
  ])('should name $what', ({ before, after, words }) => {
    expect(visitsOf(before, after)).toEqual(words);
  });

  it('should not tell somebody that they have come themselves', () => {
    const before: RoomScreen = createExampleRoomWith('Me', { isFree: true, name: 'Fritz' });

    expect(visitsOf(before, createExampleRoom())).toEqual([]);
  });
});

describe('aidOf', () => {
  it.each<{ what: string; before: Partial<Pace>; after: Partial<Pace>; by: string | null; words: string[] }>([
    { what: 'that it was switched on', before: {}, after: { countAlong: true }, by: 'Beat', words: ['Beat schaltet die Zählhilfe ein'] },
    { what: 'that it was switched off', before: { countAlong: true }, after: {}, by: 'Beat', words: ['Beat schaltet die Zählhilfe aus'] },
    { what: 'nothing to whoever has switched it', before: {}, after: { countAlong: true }, by: null, words: [] },
    { what: 'nothing about the pace', before: {}, after: { speed: 'Fast', clearByHand: false }, by: 'Beat', words: [] },
  ])('should say $what', ({ before, after, by, words }) => {
    const room = (pace: Partial<Pace>): RoomScreen => createExampleRoom({ pace: createExamplePace(pace), countAlongBy: by });

    expect(aidOf(room(before), room(after))).toEqual(words);
  });
});

describe('soundsOf', () => {
  it('should sound a card and then the own turn', () => {
    const before: RoomScreen = roomWith(createExamplePlay(OTHERS_TURN));
    const after: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick().slice(1, 2) }));

    expect(soundsOf(before, after)).toEqual(['card', 'turn']);
  });

  it('should sound a cleared table', () => {
    const before: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick(), isTrickFull: true }));

    expect(soundsOf(before, roomWith(createExamplePlay()))).toEqual(['clear']);
  });

  it('should sound a call, also when the same is said again', () => {
    const table: TableScreen = createExampleTable(OTHERS_TURN);
    const before: RoomScreen = createExampleRoomWith('Left', { lastCall: { number: 1, kind: 'Pass' } }, { table });
    const after: RoomScreen = createExampleRoomWith('Left', { lastCall: { number: 5, kind: 'Pass' } }, { table });

    expect(soundsOf(before, after)).toEqual(['call']);
  });

  it('should sound a Sidi differently from any other call', () => {
    const contract = createExampleContract();
    const before: RoomScreen = roomWith(createExampleTable({ ...OTHERS_TURN, contract }));
    const after: RoomScreen = createExampleRoomWith(
      'Left',
      { lastCall: { number: 3, kind: 'Sidi' } },
      { table: createExampleTable({ ...OTHERS_TURN, contract: { ...contract, doubled: 'Sidi', doubledBy: 'Left' } }) },
    );

    expect(soundsOf(before, after)).toEqual(['double']);
  });

  it.each<{ sound: string; result: Partial<ResultScreen> }>([
    { sound: 'roundWon', result: { isRoundWon: true } },
    { sound: 'roundLost', result: { isRoundWon: false } },
    { sound: 'gameWon', result: { isRoundWon: false, hasWon: true } },
    { sound: 'gameLost', result: { isRoundWon: true, hasWon: false } },
  ])('should sound $sound at the end', ({ sound, result }) => {
    const before: RoomScreen = roomWith(createExamplePlay({ ...OTHERS_TURN, question: 'None' }));
    const after: RoomScreen = roomWith(createExamplePlay({ ...OTHERS_TURN, question: 'None', result: createExampleResult(result) }));

    expect(soundsOf(before, after)).toEqual([sound]);
    expect(soundsOf(after, after)).toEqual([]);
  });

  it('should stay silent when nothing has happened', () => {
    const room: RoomScreen = roomWith(createExamplePlay({ trick: createExampleTrick().slice(0, 2) }));

    expect(soundsOf(room, structuredClone(room))).toEqual([]);
  });
});

describe('sentencesOf', () => {
  const BID = { lastCall: { number: 2, kind: 'Bid' }, lastBid: createExampleBid({ points: 60, type: 'Spades' }) } as const;

  it.each([
    { said: BID, names: FRENCH, words: 'Heidi bietet 60 Schaufel.' },
    { said: BID, names: SWISS, words: 'Heidi bietet 60 Schilten.' },
    { said: { lastCall: { number: 2, kind: 'Pass' } }, names: SWISS, words: 'Heidi sagt weiter.' },
  ] as const)('should say "$words"', ({ said, names, words }) => {
    const table: TableScreen = createExampleTable(OTHERS_TURN);

    expect(sentencesOf(roomWith(table), createExampleRoomWith('Left', said, { table }), names)).toEqual([words]);
  });

  it.each([
    { call: 'Sidi', next: createExampleTable, words: 'Heidi sagt Sidi!' },
    { call: 'Sidi', next: createExamplePlay, words: 'Heidi sagt Sidi!' },
    { call: 'SidiAndBarrani', next: createExamplePlay, words: 'Heidi sagt Barrani!' },
  ] as const)('should say "$words", also when it ends the bidding', ({ call, next, words }) => {
    const before: RoomScreen = roomWith(createExampleTable({ ...OTHERS_TURN, contract: createExampleContract() }));
    const after: RoomScreen = roomWith(next({ ...OTHERS_TURN, contract: createExampleContract({ doubled: call, doubledBy: 'Left' }) }));

    expect(sentencesOf(before, after, FRENCH)).toEqual([words]);
  });

  it.each([
    { by: 'Right', names: FRENCH, words: 'Trudi spielt 90 Ecke.' },
    { by: 'Me', names: SWISS, words: 'Du spielst 90 Schellen.' },
  ] as const)('should say what is played in the end: "$words"', ({ by, names, words }) => {
    const contract = createExampleContract({ by });

    expect(sentencesOf(roomWith(createExampleTable({ contract })), roomWith(createExamplePlay({ contract })), names)).toEqual([words]);
  });

  it.each([
    { names: FRENCH, words: 'Heidi spielt Herz Ass.' },
    { names: SWISS, words: 'Heidi spielt Rosen Ass.' },
  ])('should name a card with its player, and who takes the trick: "$words"', ({ names, words }) => {
    const [mine, trudis, uelis, heidis] = createExampleTrick('Left');
    const before: RoomScreen = roomWith(createExamplePlay({ ...OTHERS_TURN, trick: [mine!, trudis!, uelis!] }));
    const after: RoomScreen = roomWith(createExamplePlay({ ...OTHERS_TURN, trick: [mine!, trudis!, uelis!, heidis!], isTrickFull: true }));

    expect(sentencesOf(before, after, names)).toEqual([words, 'Stich für Heidi.']);
  });

  it('should not repeat what this person has done, only that the trick is theirs', () => {
    const [mine, ...others] = createExampleTrick('Me');
    const before: RoomScreen = roomWith(createExamplePlay({ trick: others }));
    const after: RoomScreen = roomWith(createExamplePlay({ trick: [...others, mine!], isTrickFull: true }));

    expect(sentencesOf(before, after, FRENCH)).toEqual(['Dein Stich.']);
  });

  describe('when the table counts along', () => {
    const counting = (isMade: boolean | null, table: Partial<TableScreen> = {}): RoomScreen =>
      roomWith(createExamplePlay({ ...table, count: createExampleCount({ isMade }) }));

    it.each([
      { isMade: true, names: FRENCH, words: '90 Ecke geschafft.' },
      { isMade: false, names: SWISS, words: '90 Schellen nicht mehr zu schaffen.' },
    ])('should say "$words" once, when the mark appears', ({ isMade, names, words }) => {
      const marked: RoomScreen = counting(isMade);

      expect(sentencesOf(counting(null), marked, names)).toEqual([words]);
      expect(sentencesOf(marked, marked, names)).toEqual([]);
    });

    it('should say it after who takes the trick that has decided it', () => {
      const [mine, ...others] = createExampleTrick('Left');

      const sentences: string[] = sentencesOf(
        counting(null, { trick: others }),
        counting(true, { trick: [...others, mine!], isTrickFull: true }),
        FRENCH,
      );

      expect(sentences).toEqual(['Stich für Heidi.', '90 Ecke geschafft.']);
    });

    it('should say it also when that is switched on after the trick that has decided it', () => {
      expect(sentencesOf(roomWith(createExamplePlay()), counting(false), FRENCH)).toEqual(['90 Ecke nicht mehr zu schaffen.']);
    });

    it('should say nothing when the mark goes with the next deal', () => {
      const dealt: RoomScreen = roomWith(createExampleTable({ ...OTHERS_TURN, count: createExampleCount({ isMade: null }) }));

      expect(sentencesOf(counting(true), dealt, FRENCH)).toEqual([]);
    });
  });
});
