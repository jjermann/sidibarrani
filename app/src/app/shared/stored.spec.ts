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

  it('should start anew when an older version has written something else', () => {
    localStorage.setItem(KEY, 'Anna');

    expect(TestBed.runInInjectionContext(() => stored(KEY, 'nobody'))()).toBe('nobody');
  });
});
