import { Component, effect, ElementRef, inject, untracked } from '@angular/core';
import { Me } from './shared/me';
import { TEXTS } from './texts/texts';

/** The name of this person. Whoever needs it asks `Me`; if it is missing, the field takes the focus and says so. */
@Component({
  selector: 'app-name-field',
  template: `
    <label class="name">
      <span>{{ texts.lobby.name }}</span>
      <input
        type="text"
        autocomplete="nickname"
        maxlength="20"
        enterkeyhint="done"
        aria-describedby="name-missing"
        [attr.aria-invalid]="me.isNameMissing()"
        [placeholder]="texts.lobby.namePlaceholder"
        [value]="me.name()"
        (input)="rename($event)"
      />
    </label>
    <p id="name-missing" class="missing" role="alert">{{ me.isNameMissing() ? texts.lobby.nameMissing : '' }}</p>
  `,
  styles: `
    :host {
      display: block;
    }

    .name {
      display: grid;
      gap: 6px;
      font-weight: 600;
    }

    input[aria-invalid='true'] {
      border-color: var(--gold);
    }

    .missing {
      margin-top: 6px;
      color: var(--gold);

      &:empty {
        display: none;
      }
    }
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
  }

  protected rename(event: Event): void {
    this.me.name.set((event.target as HTMLInputElement).value);
  }
}
