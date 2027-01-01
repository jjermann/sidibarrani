import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  input,
  InputSignal,
  output,
  OutputEmitterRef,
  Signal,
} from '@angular/core';
import { Bid, ContractScreen, ResultLine, ResultScreen, UsAndThem } from '../api/types';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { BID_PLACE, BidTextComponent } from './bid-text.component';
import { pointsName } from './labels';

interface ResultRow {
  readonly label: string;
  readonly us: string;
  readonly them: string;
}

/**
 * After the last trick, seen from the own side: won or lost, and every step from the card points to what is written down. At the end of
 * a game it says first of all who has won it.
 */
@Component({
  selector: 'app-round-result',
  imports: [BidTextComponent],
  templateUrl: './round-result.component.html',
  styleUrl: './round-result.component.scss',
})
export class RoundResultComponent {
  public readonly result: InputSignal<ResultScreen> = input.required<ResultScreen>();
  /** What was played, or null if nobody bid. */
  public readonly contract: InputSignal<ContractScreen | null> = input.required<ContractScreen | null>();
  /** Whose bid it was. */
  public readonly by: InputSignal<string> = input.required<string>();
  public readonly score: InputSignal<UsAndThem> = input.required<UsAndThem>();
  public readonly target: InputSignal<number> = input.required<number>();
  /** Whether others can come to this table. */
  public readonly isShared: InputSignal<boolean> = input.required<boolean>();
  public readonly isReady: InputSignal<boolean> = input.required<boolean>();
  public readonly waitingFor: InputSignal<string[]> = input.required<string[]>();
  /** Whether another game would have other rules. */
  public readonly hasNewRules: InputSignal<boolean> = input.required<boolean>();
  /** What somebody else has changed about them, in words, or empty. */
  public readonly ruleNews: InputSignal<string> = input.required<string>();
  public readonly goOn: OutputEmitterRef<void> = output();
  /** After a game: other rules or seats, or enough for today. */
  public readonly toSetup: OutputEmitterRef<void> = output();
  public readonly leave: OutputEmitterRef<void> = output();

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly isOver: Signal<boolean> = computed(() => this.result().hasWon !== null);
  protected readonly bid: Signal<Bid | null> = computed(() => this.contract()?.bid ?? null);
  protected readonly title: Signal<string> = computed(() => {
    const { hasWon, isRoundWon }: ResultScreen = this.result();

    return hasWon !== null
      ? hasWon
        ? TEXTS.result.won
        : TEXTS.result.lost
      : this.contract() === null
        ? TEXTS.result.nobodyBid
        : isRoundWon
          ? TEXTS.result.roundWon
          : TEXTS.result.roundLost;
  });
  protected readonly subtitle: Signal<string> = computed(() =>
    this.contract() === null
      ? TEXTS.result.nobodyBidHint
      : fill(this.result().isMade ? TEXTS.result.made : TEXTS.result.failed, { bid: BID_PLACE, name: this.by() }),
  );
  protected readonly rows: Signal<ResultRow[]> = computed(() => this.result().lines.map((line: ResultLine) => this.rowOf(line)));
  protected readonly reached: Signal<string> = computed(() => fill(TEXTS.result.reached, { target: this.target() }));
  protected readonly total: Signal<string> = computed(() => fill(TEXTS.result.total, { target: this.target() }));
  protected readonly button: Signal<string> = computed(() =>
    this.isReady()
      ? fill(TEXTS.result.waiting, { names: this.waitingFor().join(', ') })
      : this.result().hasWon === null
        ? TEXTS.result.next
        : TEXTS.result.again,
  );

  public constructor() {
    const host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

    // Whoever plays with keys or a screen reader is led here; everybody else notices nothing.
    afterNextRender(() => {
      host.querySelector<HTMLElement>('[role=dialog]')?.focus();
    });
  }

  private rowOf({ kind, points }: ResultLine): ResultRow {
    switch (kind) {
      case 'CardPoints':
        return { label: labelOfCardPoints(points), us: String(points.us), them: String(points.them) };
      case 'InTens':
        return { label: TEXTS.result.lines.InTens, us: String(points.us), them: String(points.them) };
      case 'Forfeited':
        return { label: TEXTS.result.lines.Forfeited, us: added(points.us), them: added(points.them) };
      case 'Bid':
        return { label: fill(TEXTS.result.lines.Bid, { points: this.bid()?.points ?? 0 }), us: added(points.us), them: added(points.them) };
      case 'Doubled':
        return { label: TEXTS.calls.doubled[this.contract()?.doubled ?? 'None'], us: added(points.us), them: added(points.them) };
    }
  }
}

function labelOfCardPoints(points: UsAndThem): string {
  const name: string | null = pointsName(Math.max(points.us, points.them));

  return name === null ? TEXTS.result.lines.CardPoints : fill(TEXTS.result.withAllTricks, { label: TEXTS.result.lines.CardPoints, name });
}

/** `+11`, `−10`, and nothing where nothing is added. */
function added(points: number): string {
  return points === 0 ? '' : points > 0 ? `+${points}` : `−${-points}`;
}
