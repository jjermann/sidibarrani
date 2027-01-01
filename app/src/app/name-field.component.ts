import { Component, DestroyRef, effect, ElementRef, inject, untracked } from '@angular/core';
import { Me } from './shared/me';
import { TEXTS } from './texts/texts';

/** The name of this person. Whoever needs it asks `Me`; if it is missing, the field takes the focus and says so. */
@Component({
  selector: 'app-name-field',
  template: `
    <div class="field">
      <label for="own-name">{{ texts.name.label }}</label>
      <input
        id="own-name"
        type="text"
        autocomplete="nickname"
        maxlength="20"
        enterkeyhint="done"
        aria-describedby="name-missing"
        [attr.aria-invalid]="me.isNameMissing()"
        [placeholder]="texts.name.placeholder"
        [value]="me.name()"
        (input)="rename($event)"
      />
      @if (me.asked() > 0) {
        <span id="name-missing" class="soft" role="alert">{{ texts.name.missing }}</span>
      }
    </div>
  `,
})
export class NameFieldComponent {
  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly me: Me = inject(Me);

  public constructor() {
    const host: HTMLElement = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

    effect(() => {
      if (this.me.asked() > 0 && untracked(this.me.isNameMissing)) {
        host.querySelector('input')?.focus();
      }
    });
    // The question belongs to what was wanted there, and does not come along to the next page.
    inject(DestroyRef).onDestroy(() => {
      this.me.asked.set(0);
    });
  }

  protected rename(event: Event): void {
    this.me.name.set((event.target as HTMLInputElement).value);
  }
}
