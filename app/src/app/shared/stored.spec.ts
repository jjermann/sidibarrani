import { TestBed } from '@angular/core/testing';
import { stored } from './stored';

const KEY: string = 'spec.stored';

describe('stored', () => {
  afterEach(() => {
    localStorage.removeItem(KEY);
  });

  it('should remember a value for the next visit', () => {
    TestBed.runInInjectionContext(() => stored(KEY, { speed: 'Normal' })).set({ speed: 'Fast' });
    TestBed.tick();

    const nextVisit: { speed: string } = TestBed.runInInjectionContext(() => stored(KEY, { speed: 'Normal' }))();

    expect(nextVisit).toEqual({ speed: 'Fast' });
  });

  it.each([
    { what: 'something that is no JSON', left: 'Anna' },
    { what: 'another kind of value', left: '{"first":"Anna"}' },
  ])('should start anew when an older version has left $what', ({ left }) => {
    localStorage.setItem(KEY, left);

    expect(TestBed.runInInjectionContext(() => stored(KEY, 'nobody'))()).toBe('nobody');
  });

  it.each([
    { what: 'a word that is gone', left: '["Slow","Turbo"]' },
    { what: 'something that is no list', left: '{"speed":"Fast"}' },
  ])('should start anew when this version does not know $what', ({ left }) => {
    localStorage.setItem(KEY, left);

    const speeds: string[] = TestBed.runInInjectionContext(() =>
      stored<string[]>(KEY, ['Normal'], (words) => words.every((word) => ['Slow', 'Normal', 'Fast'].includes(word))),
    )();

    expect(speeds).toEqual(['Normal']);
  });
});
