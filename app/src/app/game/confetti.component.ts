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
  styleUrl: './confetti.component.scss',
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
