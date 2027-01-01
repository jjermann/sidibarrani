import { Component, inject, Signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { NoticeComponent } from './notice.component';
import { Notices } from './shared/notices';

@Component({
  selector: 'app-root',
  imports: [NoticeComponent, RouterOutlet],
  template: `
    <router-outlet />
    <app-notice role="status" [text]="notice()" />
  `,
})
export class AppComponent {
  protected readonly notice: Signal<string | null> = inject(Notices).current;
}
