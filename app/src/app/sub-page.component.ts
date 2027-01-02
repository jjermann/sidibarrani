import { Component, effect, ElementRef, inject, input, InputSignal, untracked } from '@angular/core';
import { PageHeadComponent } from './page-head.component';

/**
 * A row that leads on, and the page it leads to, both with the same words. That page lies over the one before, which stays as it is, and the
 * connection to the table too.
 */
@Component({
  selector: 'app-sub-page',
  imports: [PageHeadComponent],
  template: `
    <button #row type="button" class="option option--onwards" (click)="open()">{{ title() }}</button>
    <section
      #page
      class="page"
      popover
      role="dialog"
      [attr.aria-label]="title()"
      (toggle)="follow($event, row)"
      (focusout)="stay($event, page)"
    >
      <app-page-head [title]="title()" (back)="page.hidePopover()" />
      <ng-content />
    </section>
  `,
})
export class SubPageComponent {
  private readonly host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  public readonly title: InputSignal<string> = input.required<string>();
  /** Somebody has come for this page: it opens by itself. */
  public readonly isWanted: InputSignal<boolean> = input<boolean>(false);

  public constructor() {
    effect(() => {
      if (this.isWanted()) {
        untracked(() => {
          this.open();
        });
      }
    });
  }

  /** Where there is something to type, one can begin at once; otherwise keys go on from the way back. */
  public open(): void {
    const page: HTMLElement | null = this.host.querySelector<HTMLElement>('[popover]');
    page?.showPopover();
    (page?.querySelector<HTMLElement>('input[type=text]') ?? page?.querySelector('button'))?.focus();
  }

  protected follow(event: Event, row: HTMLButtonElement): void {
    if ((event as ToggleEvent).newState === 'closed') {
      row.focus();
    }
  }

  /** Keys that lead out of the page close it: what lies below cannot be seen, and would be pressed unseen. */
  protected stay({ relatedTarget }: FocusEvent, page: HTMLElement): void {
    if (relatedTarget instanceof Node && !page.contains(relatedTarget)) {
      page.hidePopover();
    }
  }
}
