import { Component, effect, ElementRef, inject, input, InputSignal } from '@angular/core';

/** A short message above everything, also above a page or a window that is open: for that it has to be what was opened last. */
@Component({
  selector: 'app-notice',
  template: `{{ text() }}`,
  styles: `
    // It never takes a touch.
    :host {
      position: fixed;
      inset: calc(12px + env(safe-area-inset-top)) auto auto 50%;
      width: max-content;
      max-width: min(92vw, 420px);
      margin: 0;
      padding: 12px 18px;
      border: 0;
      border-radius: var(--radius);
      background: var(--paper);
      color: var(--ink);
      font-weight: 600;
      text-align: center;
      opacity: 0;
      translate: -50% -140%;
      pointer-events: none;
      transition:
        opacity 0.2s,
        translate 0.2s;
    }

    :host(.isVisible) {
      opacity: 1;
      translate: -50% 0;
    }
  `,
  host: { 'popover': 'manual', '[class.isVisible]': 'text() !== null' },
})
export class NoticeComponent {
  public readonly text: InputSignal<string | null> = input.required<string | null>();

  public constructor() {
    const host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

    effect(() => {
      this.text();
      host.hidePopover();
      host.showPopover();
    });
  }
}
