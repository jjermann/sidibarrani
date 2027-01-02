/**
 * Some browsers keep a page that one leaves just as it was, and bring it back from memory. Meanwhile the other half of the app may have played
 * on, and this page would write its old codes over the newer ones: so it starts anew.
 */
export function startAnewWhenRestored(restart: () => void): void {
  window.addEventListener('pageshow', ({ persisted }: PageTransitionEvent) => {
    if (persisted) {
      restart();
    }
  });
}
