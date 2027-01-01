import { CARD_NAMES, TEXTS } from './texts';

const FRENCH: string[] = ['Herz', 'Schaufel', 'Ecke', 'Kreuz', 'Bauer', 'Dame'];
const SWISS: string[] = ['Rosen', 'Schilten', 'Schellen', 'Eicheln', 'Banner', 'Under', 'Ober'];

function textsIn(part: unknown): string[] {
  return typeof part === 'string' ? [part] : Object.values(part as object).flatMap(textsIn);
}

describe('CARD_NAMES', () => {
  it('should call suits and cards what people call them who play with such a deck', () => {
    const kinds: string[][] = Object.values(CARD_NAMES).map(({ types, ranks }) => textsIn({ types, ranks }));
    const ofSomeDecksOnly = (name: string): boolean => /\D/.test(name) && !kinds.every((names: string[]) => names.includes(name));

    expect(kinds.map((names: string[]) => names.filter(ofSomeDecksOnly))).toEqual([FRENCH, SWISS]);
  });
});

describe('TEXTS', () => {
  it('should name no suit or card, in the singular neither, but leave a place for it: with another deck it would be wrong', () => {
    const stems: string[] = [...FRENCH, ...SWISS].map((name: string) => name.replace(/n$/, ''));
    const named: RegExp = new RegExp(`\\b(${stems.join('|')})`);

    expect(textsIn(TEXTS).filter((text: string) => named.test(text))).toEqual([]);
  });
});
