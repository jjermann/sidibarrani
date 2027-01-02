import { startAnewWhenRestored } from './when-restored';

describe('startAnewWhenRestored', () => {
  it('should start anew when the browser brings the page back from memory, and not when it is loaded', () => {
    const restart = vi.fn();
    startAnewWhenRestored(restart);

    window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: false }));
    const afterLoading: number = restart.mock.calls.length;
    window.dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true }));

    expect(afterLoading).toBe(0);
    expect(restart).toHaveBeenCalledTimes(1);
  });
});
