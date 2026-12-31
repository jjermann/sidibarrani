import { DestroyRef, inject, Injectable, WritableSignal } from '@angular/core';
import { stored } from './stored';

export type Sound = 'card' | 'clear' | 'turn' | 'call' | 'double';

/** Short sounds, made in the browser: no files to load and none to license. */
@Injectable({ providedIn: 'root' })
export class Sounds {
  private context: AudioContext | null = null;

  public readonly isOn: WritableSignal<boolean> = stored('sidibarrani.sounds', true);

  public constructor() {
    // A browser only lets a page sound after a touch, and a phone falls silent again after a call.
    const wakeUp: () => void = () => {
      this.wakeUp();
    };

    document.addEventListener('click', wakeUp);
    inject(DestroyRef).onDestroy(() => {
      document.removeEventListener('click', wakeUp);
    });
  }

  public play(sound: Sound): void {
    // Not every browser has sound, and a game goes on without it.
    if (!this.isOn() || !('AudioContext' in globalThis)) {
      return;
    }

    this.context ??= new AudioContext();

    // What could not be heard at once would be heard too late.
    if (this.context.state !== 'running') {
      this.wakeUp();

      return;
    }

    switch (sound) {
      case 'card':
        this.rustle(0.07, 1800, 0.35);
        break;
      case 'clear':
        this.rustle(0.28, 900, 0.22);
        break;
      case 'turn':
        this.tone(660, 0.12, 0.16, 0.05);
        this.tone(880, 0.22, 0.2, 0.05);
        break;
      case 'call':
        this.tone(196, 0, 0.12, 0.14);
        break;
      case 'double':
        this.tone(330, 0, 0.18, 0.14);
        this.tone(247, 0.14, 0.3, 0.14);
        break;
    }
  }

  // A browser may refuse, Safari for instance during a call: then the game goes on without sound.
  private wakeUp(): void {
    this.context?.resume().catch(() => undefined);
  }

  private rustle(seconds: number, frequency: number, volume: number): void {
    const context: AudioContext | null = this.context;

    if (context === null) {
      return;
    }

    const length: number = Math.floor(context.sampleRate * seconds);
    const buffer: AudioBuffer = context.createBuffer(1, length, context.sampleRate);
    const samples: Float32Array = buffer.getChannelData(0);
    samples.forEach((_: number, index: number) => {
      samples[index] = (Math.random() * 2 - 1) * (1 - index / length) ** 2;
    });
    const source: AudioBufferSourceNode = new AudioBufferSourceNode(context, { buffer });
    source
      .connect(new BiquadFilterNode(context, { type: 'bandpass', frequency, Q: 0.7 }))
      .connect(new GainNode(context, { gain: volume }))
      .connect(context.destination);
    source.start();
  }

  private tone(frequency: number, delay: number, seconds: number, volume: number): void {
    const context: AudioContext | null = this.context;

    if (context === null) {
      return;
    }

    const start: number = context.currentTime + delay;
    const gain: GainNode = new GainNode(context, { gain: 0 });
    gain.gain.setValueAtTime(0, start);
    gain.gain.linearRampToValueAtTime(volume, start + 0.02);
    gain.gain.exponentialRampToValueAtTime(0.001, start + seconds);
    const oscillator: OscillatorNode = new OscillatorNode(context, { type: 'triangle', frequency });
    oscillator.connect(gain).connect(context.destination);
    oscillator.start(start);
    oscillator.stop(start + seconds);
  }
}
