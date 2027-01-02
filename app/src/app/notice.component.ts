import { Component, effect, ElementRef, inject, input, InputSignal } from '@angular/core';

/** A short message above everything, also above a page or a window that is open: for that it has to be what was opened last. */
@Component({
  selector: 'app-notice',
  template: `{{ text() }}`,
  styleUrl: './notice.component.scss',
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
