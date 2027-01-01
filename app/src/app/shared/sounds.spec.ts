import { TestBed } from '@angular/core/testing';
import { Sounds } from './sounds';

/** Counts what would be heard instead of making a noise. */
function stubAudio(state: AudioContextState): { started: number; resumed: number } {
  const heard: { started: number; resumed: number } = { started: 0, resumed: 0 };
  const start = (): void => {
    heard.started++;
  };
  vi.spyOn(AudioContext.prototype, 'state', 'get').mockReturnValue(state);
  vi.spyOn(AudioContext.prototype, 'resume').mockImplementation(() => {
    heard.resumed++;

    return Promise.resolve();
  });
  vi.spyOn(AudioBufferSourceNode.prototype, 'start').mockImplementation(start);
  vi.spyOn(OscillatorNode.prototype, 'start').mockImplementation(start);
  vi.spyOn(OscillatorNode.prototype, 'stop').mockImplementation(() => undefined);

  return heard;
}

describe('Sounds', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
    localStorage.removeItem('sidibarrani.sounds');
  });

  it.each(['card', 'clear', 'turn', 'call', 'double', 'roundWon', 'roundLost', 'gameWon', 'gameLost'] as const)(
    'should sound a %s',
    (sound) => {
      const heard = stubAudio('running');

      TestBed.inject(Sounds).play(sound);

      expect(heard.started).toBeGreaterThan(0);
    },
  );

  it('should be silent when switched off', () => {
    const heard = stubAudio('running');
    const sounds: Sounds = TestBed.inject(Sounds);

    sounds.isOn.set(false);
    sounds.play('card');

    expect(heard.started).toBe(0);
  });

  it('should stay silent for whoever switched them off in a published version', () => {
    localStorage.setItem('sidibarrani.sounds', 'false');

    expect(TestBed.inject(Sounds).isOn()).toBe(false);
  });

  it('should drop a sound the browser does not allow yet and try again with the next touch', () => {
    const heard = stubAudio('suspended');

    TestBed.inject(Sounds).play('card');
    const atOnce: number = heard.resumed;
    document.body.click();

    expect(heard.started).toBe(0);
    expect(atOnce).toBe(1);
    expect(heard.resumed).toBe(2);
  });

  // What nobody catches would show "Das hat nicht geklappt." with every touch.
  it('should go on without a word when the browser refuses to sound', async () => {
    const uncaught: unknown[] = [];
    const note = (event: PromiseRejectionEvent): void => {
      event.preventDefault();
      uncaught.push(event.reason);
    };
    window.addEventListener('unhandledrejection', note);
    onTestFinished(() => {
      window.removeEventListener('unhandledrejection', note);
    });
    vi.spyOn(AudioContext.prototype, 'state', 'get').mockReturnValue('suspended');
    // No mock: that one would catch the refusal itself.
    const resume = Object.getOwnPropertyDescriptor(AudioContext.prototype, 'resume')!;
    AudioContext.prototype.resume = () => Promise.reject(new DOMException('Failed to start the audio device'));
    onTestFinished(() => {
      Object.defineProperty(AudioContext.prototype, 'resume', resume);
    });

    TestBed.inject(Sounds).play('card');
    document.body.click();
    await new Promise((resolve) => setTimeout(resolve, 20));

    expect(uncaught).toEqual([]);
  });

  it('should not stop the game in a browser without sound', () => {
    vi.stubGlobal('AudioContext', undefined);
    Reflect.deleteProperty(globalThis, 'AudioContext');

    expect(() => {
      TestBed.inject(Sounds).play('card');
    }).not.toThrow();
  });
});
