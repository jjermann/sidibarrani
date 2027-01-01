import { Component, computed, inject, Signal } from '@angular/core';
import { Deck } from '../api/types';
import { Decks } from '../cards/decks';

/** A piece of a text: only words, or something that leads elsewhere. */
interface Piece {
  readonly text: string;
  readonly address: string | null;
}

interface Credit {
  readonly key: string;
  readonly name: string;
  readonly pieces: Piece[];
}

const ADDRESS: RegExp = /(https:\/\/[^\s),]+)/;

/** Whose work the pictures of the cards are, as every deck says it itself. */
@Component({
  selector: 'app-about',
  template: `
    <section class="box">
      <dl>
        @for (credit of credits(); track credit.key) {
          <dt>{{ credit.name }}</dt>
          <dd>
            @for (piece of credit.pieces; track $index) {
              @if (piece.address === null) {
                <span [textContent]="piece.text"></span>
              } @else {
                <a target="_blank" rel="noopener" [href]="piece.address" [textContent]="piece.text"></a>
              }
            }
          </dd>
        }
      </dl>
    </section>
  `,
  styles: `
    dd {
      overflow-wrap: anywhere;
    }

    a {
      color: var(--on-felt);
      white-space: nowrap;
    }
  `,
})
export class AboutComponent {
  private readonly decks: Decks = inject(Decks);

  protected readonly credits: Signal<Credit[]> = computed(() =>
    this.decks.available().map(({ key, name, origin, licence }: Deck) => ({ key, name, pieces: piecesOf(`${origin} ${licence}`) })),
  );
}

/** Of an address one only reads where it leads: `https://github.com/htdebeer/SVG-cards` → `github.com` */
function piecesOf(text: string): Piece[] {
  return text
    .split(ADDRESS)
    .map((piece: string, index: number) =>
      index % 2 === 0 ? { text: piece, address: null } : { text: new URL(piece).host.replace(/^www\./, ''), address: piece },
    );
}
