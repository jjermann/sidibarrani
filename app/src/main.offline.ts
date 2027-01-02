import { ApplicationRef, ErrorHandler, provideBrowserGlobalErrorListeners } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding, withHashLocation, withInMemoryScrolling } from '@angular/router';
import { Line } from './app/api/line';
import { AppComponent } from './app/app.component';
import { ROUTES } from './app/app.routes';
import { KeptFiles } from './app/offline/kept-files';
import { LineInPage } from './app/offline/line-in-page';
import { onlyWindow } from './app/offline/only-window';
import { VisibleErrors } from './app/shared/visible-errors';
import { startAnewWhenRestored } from './app/shared/when-restored';

let app: ApplicationRef | null = null;
const restart: () => void = () => {
  location.reload();
};
// At once, and not only when the page is gone: what it still kept until then would take the place of the newer game, which another window or
// the next page has played.
const giveAway: () => void = () => {
  app?.destroy();
  restart();
};

// The same app with its tables inside the page. Addresses go behind a "#": there is only a folder of files, and no server that would
// know what to answer to /tisch/ABC234.
startAnewWhenRestored(giveAway);
onlyWindow(document.querySelector('app-root main') ?? document.body, giveAway)
  .then(() =>
    bootstrapApplication(AppComponent, {
      providers: [
        provideBrowserGlobalErrorListeners(),
        provideRouter(ROUTES, withComponentInputBinding(), withHashLocation(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
        { provide: ErrorHandler, useClass: VisibleErrors },
        { provide: Line, useClass: LineInPage },
      ],
    }),
  )
  .then((started: ApplicationRef) => {
    app = started;

    return app.injector.get(KeptFiles).keep(app.injector.get(Line).request('/api/rules'), restart);
  })
  .catch((error: unknown) => {
    console.error(error);
  });
