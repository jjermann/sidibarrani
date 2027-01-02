import { ErrorHandler, provideBrowserGlobalErrorListeners } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';
import { AppComponent } from './app/app.component';
import { ROUTES } from './app/app.routes';
import { VisibleErrors } from './app/shared/visible-errors';
import { startAnewWhenRestored } from './app/shared/when-restored';

// Without internet nobody hands this page out again, and the browser would show one of its own: then it starts anew with the line.
startAnewWhenRestored(() => {
  if (navigator.onLine) {
    location.reload();
  } else {
    window.addEventListener('online', () => {
      location.reload();
    });
  }
});

bootstrapApplication(AppComponent, {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(ROUTES, withComponentInputBinding(), withInMemoryScrolling({ scrollPositionRestoration: 'top' })),
    { provide: ErrorHandler, useClass: VisibleErrors },
  ],
}).catch((error: unknown) => {
  console.error(error);
});
