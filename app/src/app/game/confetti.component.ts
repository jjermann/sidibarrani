import { Component } from '@angular/core';

const PIECES: number = 110;
const COLOURS: string[] = ['var(--gold)', 'var(--paper)', 'var(--danger)', '#63b98f'];

/** Where a piece of paper flies, how it tumbles and what it looks like, for the styles below. */
type Piece = Readonly<Record<`--${string}`, string>>;

/** Paper that bursts out of the middle and falls, for two seconds. One only sees it: every touch goes through to what lies below. */
@Component({
  selector: 'app-confetti',
  template: `
    @for (piece of pieces; track piece) {
      <i [style]="piece"></i>
    }
  `,
  styles: `
    :host {
      position: fixed;
      z-index: 13;
      inset: 0;
      overflow: hidden;
      pointer-events: none;
    }

    i {
      position: absolute;
      top: 45%;
      left: 50%;
      width: var(--size);
      height: calc(var(--size) * 1.6);
      background: var(--colour);
      animation: fly 2s var(--late) both;
    }

    @keyframes fly {
      from {
        scale: 0.3;
        animation-timing-function: cubic-bezier(0.1, 0.85, 0.35, 1);
      }

      35% {
        scale: 1;
        translate: var(--x) var(--y);
        animation-timing-function: cubic-bezier(0.5, 0, 0.9, 0.6);
      }

      75% {
        opacity: 1;
      }

      to {
        opacity: 0;
        rotate: var(--turn);
        translate: calc(var(--x) * 1.1) calc(var(--y) + 60dvh);
      }
    }
  `,
  host: { 'aria-hidden': 'true' },
})
export class ConfettiComponent {
  protected readonly pieces: Piece[] = Array.from({ length: PIECES }, (_: unknown, index: number) => {
    const angle: number = between(0, 2 * Math.PI);
    const reach: number = Math.sqrt(Math.random());

    return {
      '--colour': COLOURS[index % COLOURS.length] ?? '',
      '--size': `${between(1.6, 2.8)}vmin`,
      '--x': `${56 * reach * Math.cos(angle)}vw`,
      '--y': `${38 * reach * Math.sin(angle) - 12}dvh`,
      '--turn': `${between(-1, 1)} ${between(-1, 1)} ${between(-1, 1)} ${between(500, 1100)}deg`,
      '--late': `${between(0, 150)}ms`,
    };
  });
}

function between(least: number, most: number): number {
  return least + Math.random() * (most - least);
}
