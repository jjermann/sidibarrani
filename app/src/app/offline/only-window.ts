import { TEXTS } from '../texts/texts';

const LOCK: string = 'sidibarrani.plays';
/** A page that is loaded anew gives the lock back a moment after the next one asks for it, and a slow phone takes its time. */
const PATIENCE_MS: number = 2000;

/**
 * Ends once this window is the one that plays: two would play two copies of the same game, and the last one would win. A second one says so
 * and offers to go on here, because the other one may be a forgotten tab.
 *
 * @param page where it says so, as long as the app is not there
 * @param restart loads the page anew: another window has taken the game over, or a new version has come there
 */
export async function onlyWindow(page: Element, restart: () => void): Promise<void> {
  // Browsers only have locks with HTTPS, and on the computer itself.
  if (!('locks' in navigator) || (await hold({ signal: AbortSignal.timeout(PATIENCE_MS) }, restart))) {
    return;
  }

  const sentence: HTMLElement = document.createElement('p');
  const button: HTMLButtonElement = document.createElement('button');
  // A new version may take over in the other window. What was loaded here then belongs to the old one, whose files are gone. But that window
  // goes first: somebody has just touched it, and there the game shall go on.
  const files: ServiceWorkerContainer | null = 'serviceWorker' in navigator ? navigator.serviceWorker : null;
  const restartLater: () => void = () => {
    button.disabled = true;
    setTimeout(restart, PATIENCE_MS);
  };
  files?.addEventListener('controllerchange', restartLater);
  await new Promise<void>((resolve) => {
    sentence.textContent = TEXTS.offline.otherWindow;
    button.textContent = TEXTS.offline.playHere;
    button.className = 'primary';
    button.onclick = (): void => {
      resolve();
    };
    page.lastElementChild?.replaceWith(sentence, button);
  });
  files?.removeEventListener('controllerchange', restartLater);
  await hold({ steal: true }, restart);
}

/** Takes the lock for as long as the window is open. Says whether that went well; if it is taken away later, `lost` happens. */
function hold(options: LockOptions, lost: () => void): Promise<boolean> {
  return new Promise<boolean>((resolve) => {
    let isHeld: boolean = false;

    navigator.locks
      .request(LOCK, options, () => {
        isHeld = true;
        resolve(true);

        // Some iPhones keep the lock of a page that was only left (WebKit 283528), and the next one would say that the game is open elsewhere.
        return new Promise<void>((giveBack) => {
          window.addEventListener('pagehide', () => {
            giveBack();
          });
        });
      })
      .catch(() => {
        if (isHeld) {
          lost();
        } else {
          resolve(false);
        }
      });
  });
}
