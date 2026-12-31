import { Component, computed, DestroyRef, inject, input, InputSignal, linkedSignal, Signal, signal, WritableSignal } from '@angular/core';

const SECOND: number = 1000;
const TICK_MS: number = 250;

/** How long a question still stays: seconds that count down and a line that gets shorter. Every view brings the time that is left. */
@Component({
  selector: 'app-countdown',
  template: `<span class="seconds">{{ seconds() }}</span
    ><span class="line"><span class="line__left" [style.width.%]="percent()"></span></span>`,
  styles: `
    :host {
      display: inline-flex;
      gap: 8px;
      align-items: center;
    }

    .seconds {
      min-width: 1.3em;
      font-variant-numeric: tabular-nums;
      text-align: right;
    }

    .line {
      width: 72px;
      height: 6px;
      border-radius: 3px;
      background: rgb(0 0 0 / 35%);
      overflow: hidden;

      &__left {
        display: block;
        height: 100%;
        background: currentcolor;
        transition: width 0.25s linear;
      }
    }
  `,
})
export class CountdownComponent {
  public readonly milliseconds: InputSignal<number> = input.required<number>();

  private readonly now: WritableSignal<number> = signal(Date.now());
  private readonly endsAt: Signal<number> = computed(() => Date.now() + this.milliseconds());
  private readonly atFirst: Signal<number> = linkedSignal<number, number>({
    source: this.milliseconds,
    computation: (milliseconds, previous) => previous?.value ?? milliseconds,
  });
  private readonly left: Signal<number> = computed(() => Math.max(0, this.endsAt() - this.now()));

  protected readonly seconds: Signal<number> = computed(() => Math.ceil(this.left() / SECOND));
  protected readonly percent: Signal<number> = computed(() => (100 * this.left()) / this.atFirst());

  public constructor() {
    const timer: ReturnType<typeof setInterval> = setInterval(() => {
      this.now.set(Date.now());
    }, TICK_MS);

    inject(DestroyRef).onDestroy(() => {
      clearInterval(timer);
    });
  }
}
