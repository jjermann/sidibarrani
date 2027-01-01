import { Component, input, InputSignal, output, OutputEmitterRef } from '@angular/core';
import { TEXTS } from './texts/texts';

/** What every page but the first begins with, always at the same place: the way back, and its title. */
@Component({
  selector: 'app-page-head',
  template: `
    <button type="button" class="icon icon--back" [attr.aria-label]="backTo()" (click)="back.emit()"></button>
    <h1>{{ title() }}</h1>
  `,
  styles: `
    :host {
      display: flex;
      align-items: center;
      margin-left: -16px;
    }

    h1 {
      min-width: 0;
      overflow-wrap: anywhere;
    }

    .icon--back {
      position: relative;

      &::before {
        right: 14px;
        width: 0.6em;
        height: 0.6em;
        border-color: #fff;
        rotate: 225deg;
      }
    }
  `,
})
export class PageHeadComponent {
  public readonly title: InputSignal<string> = input.required<string>();
  /** Where the way back leads, for somebody who does not see the arrow. */
  public readonly backTo: InputSignal<string> = input<string>(TEXTS.common.back);
  public readonly back: OutputEmitterRef<void> = output();
}
