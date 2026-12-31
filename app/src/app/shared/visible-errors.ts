import { ErrorHandler, inject, Injectable } from '@angular/core';
import { TEXTS } from '../texts/texts';
import { Notices } from './notices';

/** An error nobody caught: without this only the console knows, and the person wonders why nothing happens. */
@Injectable()
export class VisibleErrors implements ErrorHandler {
  private readonly notices: Notices = inject(Notices);

  public handleError(error: unknown): void {
    console.error(error);
    this.notices.show(TEXTS.errors.unexpected);
  }
}
