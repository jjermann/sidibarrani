import {
  Component,
  computed,
  inject,
  input,
  InputSignal,
  linkedSignal,
  output,
  OutputEmitterRef,
  Signal,
  WritableSignal,
} from '@angular/core';
import { Bid, BidChoice, BidStep, GameType, TableScreen, TypedAnswer } from '../api/types';
import { Suits } from '../cards/suits';
import { TypeIconComponent } from '../cards/type-icon.component';
import { TEXTS } from '../texts/texts';
import { BidTextComponent } from './bid-text.component';
import { pointsLabel } from './labels';

interface TypeButton {
  readonly type: GameType;
  readonly name: string;
}

/**
 * Everything one can say in the bidding. It stays the same from the first to the last call, and what is not possible is only
 * greyed out: nothing moves under a finger. A bid can be prepared while others think.
 */
@Component({
  selector: 'app-bidding-panel',
  imports: [BidTextComponent, TypeIconComponent],
  templateUrl: './bidding-panel.component.html',
  styleUrl: './bidding-panel.component.scss',
  host: { 'role': 'group', '[attr.aria-label]': 'texts.table.bidding' },
})
export class BiddingPanelComponent {
  private readonly suits: Suits = inject(Suits);

  public readonly table: InputSignal<TableScreen> = input.required<TableScreen>();
  /** Whether the rules know a Sidi at all. */
  public readonly hasDoubling: InputSignal<boolean> = input.required<boolean>();
  public readonly answered: OutputEmitterRef<number> = output<number>();

  protected readonly texts: typeof TEXTS = TEXTS;
  // What could be bid before stays in sight when nothing can be bid any more.
  private readonly bids: Signal<BidChoice | null> = linkedSignal<BidChoice | null, BidChoice | null>({
    source: () => this.table().bids,
    computation: (bids, previous) => bids ?? previous?.value ?? null,
  });
  private readonly steps: Signal<BidStep[]> = computed(() => this.bids()?.steps ?? []);
  private readonly suggested: Signal<GameType | null> = computed(() => this.bids()?.startWith ?? null);
  // Both choices follow a value and not the bids, which are a new object with every view: the choice of a finger stays.
  protected readonly type: WritableSignal<GameType | null> = linkedSignal<GameType | null, GameType | null>({
    source: this.suggested,
    computation: (suggested: GameType | null) => suggested,
  });
  // What was prepared stays as long as it can be bid; otherwise it starts again at the lowest possible bid.
  private readonly index: WritableSignal<number> = linkedSignal<BidStep[], number>({
    source: this.steps,
    computation: (steps, previous) =>
      Math.max(
        0,
        steps.findIndex((step: BidStep) => step.points === previous?.source[previous.value]?.points),
      ),
  });
  private readonly step: Signal<BidStep | null> = computed(() => this.steps()[this.index()] ?? null);
  private readonly chosen: Signal<TypedAnswer | null> = computed(
    () => this.step()?.types.find((typed: TypedAnswer) => typed.type === this.type()) ?? this.step()?.types[0] ?? null,
  );

  protected readonly types: Signal<TypeButton[]> = computed(() =>
    (this.step()?.types ?? []).map((typed: TypedAnswer) => ({ type: typed.type, name: this.suits.names().types[typed.type] })),
  );
  protected readonly points: Signal<string> = computed(() => (this.step() === null ? '–' : pointsLabel(this.step()?.points ?? 0)));
  protected readonly canPrepare: Signal<boolean> = computed(() => this.table().bids !== null);
  protected readonly canLower: Signal<boolean> = computed(() => this.canPrepare() && this.index() > 0);
  protected readonly canRaise: Signal<boolean> = computed(() => this.canPrepare() && this.index() < this.steps().length - 1);
  protected readonly canBid: Signal<boolean> = computed(
    () => this.canPrepare() && this.table().isMyTurn && this.table().question === 'Speak',
  );
  protected readonly bid: Signal<Bid | null> = computed(() => {
    const step: BidStep | null = this.step();
    const chosen: TypedAnswer | null = this.chosen();

    return step === null || chosen === null ? null : { points: step.points, type: chosen.type };
  });

  /** "Weiter" and "Nichts sagen" are the same wish: leave it as it is. */
  protected readonly leaveIt: Signal<number | null> = computed(() => this.table().pass ?? this.table().nothing);
  protected readonly leaveItText: Signal<string> = computed(() => (this.table().nothing === null ? TEXTS.calls.Pass : TEXTS.calls.Nothing));
  protected readonly double: Signal<number | null> = computed(() => this.table().barrani ?? this.table().sidi);
  private readonly whatIsDoubled: Signal<string> = computed(() => JSON.stringify(this.table().contract));
  // A Sidi cannot be taken back, so it takes two taps. The first one counts for this bid, whoever passes in the meantime.
  protected readonly isSure: WritableSignal<boolean> = linkedSignal<string, boolean>({
    source: this.whatIsDoubled,
    computation: () => false,
  });
  protected readonly doubleText: Signal<string> = computed(() =>
    this.isSure() ? TEXTS.calls.sayAgain : this.table().barrani === null ? TEXTS.calls.saySidi : TEXTS.calls.sayBarrani,
  );

  protected move(by: number): void {
    this.index.update((index: number) => index + by);
  }

  protected say(answer: number | null | undefined): void {
    if (answer !== null && answer !== undefined) {
      this.answered.emit(answer);
    }
  }

  protected sayBid(): void {
    this.say(this.chosen()?.answer);
  }

  protected sayDouble(): void {
    if (this.isSure()) {
      this.say(this.double());
    }

    this.isSure.update((isSure: boolean) => !isSure);
  }
}
