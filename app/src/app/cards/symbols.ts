import { DeckSuits, GameType } from '../api/types';

/** A part of a symbol, on a field of 32 x 32. */
export interface Shape {
  readonly colour: 'ink' | 'red' | 'yellow' | 'green' | 'white';
  readonly path: string;
}

/** How a game type is drawn: what comes later lies on top. */
export type CardSymbol = Shape[];

/** The arrows follow the names: from the top down, and from below upwards. */
const WITHOUT_TRUMP: Record<'Obenabe' | 'Undenufe', CardSymbol> = {
  Obenabe: [{ colour: 'ink', path: 'M16 28 4 14H12V4H20V14H28Z' }],
  Undenufe: [{ colour: 'ink', path: 'M16 4 28 18H20V28H12V18H4Z' }],
};

/**
 * Drawn instead of written: at a small size the characters of a font for spades and clubs look alike, and there are none for the Swiss suits.
 * Those are drawn as on the cards of `swiss-hasle`, and like the French ones each has an outline of its own.
 */
export const SYMBOLS: Record<DeckSuits, Record<GameType, CardSymbol>> = {
  French: {
    Hearts: [{ colour: 'red', path: 'M16 28C6 20 3 15 3 10.500A6.500 6.500 0 0 1 16 8a6.500 6.500 0 0 1 13 2.500C29 15 26 20 16 28Z' }],
    Spades: [{ colour: 'ink', path: 'M16 2C10 9 3 13 3 19a6 6 0 0 0 11 3.300L12 30h8l-2-7.700A6 6 0 0 0 29 19C29 13 22 9 16 2Z' }],
    Diamonds: [{ colour: 'red', path: 'M16 2 26 16 16 30 6 16Z' }],
    Clubs: [
      {
        colour: 'ink',
        path: 'M16 2.500a5.800 5.800 0 0 1 4.600 9.300 6.100 6.100 0 1 1-2.900 10.500L20 30h-8l2.300-7.700a6.100 6.100 0 1 1-2.900-10.500A5.800 5.800 0 0 1 16 2.500Z',
      },
    ],
    ...WITHOUT_TRUMP,
  },
  Swiss: {
    // A rose: five petals around a red heart.
    Hearts: [
      {
        colour: 'yellow',
        path: 'M20.500 9.800A5.500 5.500 0 1 1 23.200 18.300 5.500 5.500 0 1 1 16 23.600 5.500 5.500 0 1 1 8.800 18.300 5.500 5.500 0 1 1 11.500 9.800 5.500 5.500 0 1 1 20.500 9.800Z',
      },
      { colour: 'red', path: 'M11.600 16a4.400 4.400 0 1 0 8.800 0 4.400 4.400 0 1 0-8.800 0Z' },
    ],
    // A shield with a broad band across.
    Spades: [
      { colour: 'white', path: 'M4 3.500H28V15C28 22 23 27 16 30 9 27 4 22 4 15Z' },
      { colour: 'ink', path: 'M4 3.500H12.500L27.500 18.500C26.500 22 24.500 24.500 22 26.500L4 8.500Z' },
    ],
    // A round bell: its loop, the band around it and the hole below.
    Diamonds: [
      { colour: 'yellow', path: 'M13.400 4.200a2.600 2.600 0 1 0 5.200 0 2.600 2.600 0 1 0-5.200 0Z' },
      { colour: 'yellow', path: 'M4.500 18.500a11.500 11.500 0 1 0 23 0 11.500 11.500 0 1 0-23 0Z' },
      { colour: 'red', path: 'M4.900 15H27.100V19.500H4.900Z' },
      { colour: 'ink', path: 'M13.800 25a2.200 2.200 0 1 0 4.400 0 2.200 2.200 0 1 0-4.400 0Z' },
    ],
    // An acorn standing in its cup.
    Clubs: [
      { colour: 'yellow', path: 'M8 20V12C8 8 11 6 14 5L16 1.500 18 5C21 6 24 8 24 12V20Z' },
      { colour: 'green', path: 'M5.500 18.500H26.500C27 24.500 22 28 16 28 10 28 5 24.500 5.500 18.500Z' },
      { colour: 'ink', path: 'M14.400 28H17.600V31.500H14.400Z' },
    ],
    ...WITHOUT_TRUMP,
  },
};
