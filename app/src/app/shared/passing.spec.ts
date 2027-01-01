import { TestBed } from '@angular/core/testing';
import { passing, Passing } from './passing';

describe('passing', () => {
  let message: Passing<string>;

  beforeEach(() => {
    vi.useFakeTimers();
    message = TestBed.runInInjectionContext(() => passing<string>());
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should go by itself after its time', () => {
    message.show('first', 1000);

    vi.advanceTimersByTime(999);
    const before: string | null = message.current();
    vi.advanceTimersByTime(1);

    expect(before).toBe('first');
    expect(message.current()).toBeNull();
  });

  it('should give the next one its full time', () => {
    message.show('first', 1000);
    vi.advanceTimersByTime(900);

    message.show('second', 1000);
    vi.advanceTimersByTime(900);

    expect(message.current()).toBe('second');
  });
});
