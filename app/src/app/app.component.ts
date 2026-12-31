import { Component, inject, Signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Notices } from './shared/notices';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <router-outlet />
    <div class="notice" [class.notice--visible]="notice() !== null" role="status">{{ notice() }}</div>
  `,
  styles: `
    .notice {
      position: fixed;
      z-index: 20;
      top: calc(12px + env(safe-area-inset-top));
      left: 50%;
      max-width: min(92vw, 420px);
      padding: 12px 18px;
      border-radius: var(--radius);
      background: var(--paper);
      color: var(--ink);
      font-weight: 600;
      opacity: 0;
      transform: translate(-50%, -140%);
      transition:
        opacity 0.2s,
        transform 0.2s;
      pointer-events: none;
    }

    .notice--visible {
      opacity: 1;
      transform: translate(-50%, 0);
    }
  `,
})
export class AppComponent {
  protected readonly notice: Signal<string | null> = inject(Notices).current;
}
