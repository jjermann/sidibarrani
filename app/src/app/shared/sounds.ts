import { DestroyRef, inject, Injectable, WritableSignal } from '@angular/core';
import { stored } from './stored';

export type Sound = 'card' | 'clear' | 'turn' | 'call' | 'double' | 'roundWon' | 'roundLost' | 'gameWon' | 'gameLost';

/** A bar of wood that is struck: when, how high, how long it rings and how loud. Times in seconds. */
type Bar = readonly [at: number, hertz: number, rings: number, volume: number];
/** Something that slides over the cloth: when, for how long, how bright at its beginning and its end, and how loud. */
type Slide = readonly [at: number, lasts: number, from: number, to: number, volume: number];

// The first three come again and again, and are softer than what happens seldom.
const SCORES: Record<Sound, { readonly bars: Bar[]; readonly slides: Slide[] }> = {
  // It slides a little and falls flat.
  card: { bars: [[0.05, 120, 0.1, 0.3]], slides: [[0, 0.09, 3400, 1500, 0.18]] },
  // Four cards are pulled together.
  clear: { bars: [], slides: [[0, 0.32, 900, 2800, 0.42]] },
  // Two soft notes upwards: your turn.
  turn: {
    bars: [
      [0, 784, 0.6, 0.12],
      [0.11, 1175, 0.9, 0.12],
    ],
    slides: [],
  },
  // A knuckle on the table.
  call: { bars: [[0, 196, 0.11, 0.9]], slides: [[0, 0.015, 2200, 2200, 0.5]] },
  // Two hard knocks and something dark behind them.
  double: {
    bars: [
      [0, 165, 0.16, 0.7],
      [0.15, 165, 0.16, 0.7],
      [0.3, 98, 1.3, 0.6],
      [0.3, 233, 1, 0.22],
    ],
    slides: [],
  },
  roundWon: {
    bars: [
      [0.15, 523, 0.7, 0.2],
      [0.27, 659, 0.7, 0.2],
      [0.39, 784, 1, 0.22],
    ],
    slides: [],
  },
  roundLost: {
    bars: [
      [0.15, 392, 0.7, 0.22],
      [0.35, 311, 1.1, 0.22],
    ],
    slides: [],
  },
  gameWon: {
    bars: [
      [0.15, 523, 0.6, 0.2],
      [0.27, 659, 0.6, 0.2],
      [0.39, 784, 0.6, 0.2],
      [0.51, 1047, 1.4, 0.22],
      [0.75, 784, 1.4, 0.16],
      [0.75, 1319, 1.6, 0.16],
    ],
    slides: [],
  },
  gameLost: {
    bars: [
      [0.15, 440, 0.7, 0.22],
      [0.4, 349, 0.7, 0.22],
      [0.65, 294, 1.5, 0.24],
      [0.65, 147, 1.5, 0.3],
    ],
    slides: [],
  },
};

/** What makes a bar sound like wood and not like a machine: a second, much higher tone that is gone at once. */
const OVERTONE: { readonly times: number; readonly volume: number; readonly rings: number } = { times: 3.93, volume: 0.3, rings: 0.25 };
const ROOM: { readonly seconds: number; readonly volume: number } = { seconds: 0.45, volume: 0.35 };

/** Short sounds, made in the browser: no files to load and none to license. */
@Injectable({ providedIn: 'root' })
export class Sounds {
  private context: AudioContext | null = null;
  private table: AudioNode | null = null;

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

    const { bars, slides } = SCORES[sound];
    const context: AudioContext = this.context;
    const table: AudioNode = (this.table ??= roomIn(context));
    bars.forEach(([at, hertz, rings, volume]: Bar) => {
      strike(context, table, [at, hertz, rings, volume]);
      strike(context, table, [at, hertz * OVERTONE.times, rings * OVERTONE.rings, volume * OVERTONE.volume]);
    });
    slides.forEach((slide: Slide) => {
      slideOver(context, table, slide);
    });
  }

  // A browser may refuse, Safari for instance during a call: then the game goes on without sound.
  private wakeUp(): void {
    this.context?.resume().catch(() => undefined);
  }
}

/** Where everything is played: a little of it comes back from the walls, and nothing gets too loud when much happens at once. */
function roomIn(context: AudioContext): AudioNode {
  const table: AudioNode = new GainNode(context);
  const limit: AudioNode = new DynamicsCompressorNode(context);
  const walls: AudioNode = new ConvolverNode(context, { buffer: noise(context, ROOM.seconds, 3) });
  table.connect(limit).connect(context.destination);
  table
    .connect(walls)
    .connect(new GainNode(context, { gain: ROOM.volume }))
    .connect(limit);

  return table;
}

function strike(context: AudioContext, table: AudioNode, [at, hertz, rings, volume]: Bar): void {
  const start: number = context.currentTime + at;
  const gain: GainNode = new GainNode(context, { gain: 0 });
  gain.gain.setValueAtTime(0, start);
  gain.gain.linearRampToValueAtTime(volume, start + 0.004);
  gain.gain.exponentialRampToValueAtTime(0.0005, start + rings);
  const bar: OscillatorNode = new OscillatorNode(context, { frequency: hertz });
  bar.connect(gain).connect(table);
  bar.start(start);
  bar.stop(start + rings);
}

function slideOver(context: AudioContext, table: AudioNode, [at, lasts, from, to, volume]: Slide): void {
  const start: number = context.currentTime + at;
  const filter: BiquadFilterNode = new BiquadFilterNode(context, { type: 'bandpass', frequency: from, Q: 0.8 });
  filter.frequency.setValueAtTime(from, start);
  filter.frequency.exponentialRampToValueAtTime(to, start + lasts);
  const source: AudioBufferSourceNode = new AudioBufferSourceNode(context, { buffer: noise(context, lasts, 1.5) });
  source
    .connect(filter)
    .connect(new GainNode(context, { gain: volume }))
    .connect(table);
  source.start(start);
}

/** Noise that dies away, the faster the higher `fading` is. */
function noise(context: AudioContext, seconds: number, fading: number): AudioBuffer {
  const length: number = Math.ceil(context.sampleRate * seconds);
  const buffer: AudioBuffer = context.createBuffer(1, length, context.sampleRate);
  const samples: Float32Array = buffer.getChannelData(0);
  samples.forEach((_: number, index: number) => {
    samples[index] = (Math.random() * 2 - 1) * (1 - index / length) ** fading;
  });

  return buffer;
}
