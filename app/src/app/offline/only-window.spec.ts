import { page } from 'vitest/browser';
import { press } from '../testing/page';
import { onlyWindow } from './only-window';

const LOCK: string = 'sidibarrani.plays';
/** Longer than it waits before it says so, or starts anew. */
const LONGER_THAN_IT_WAITS_MS: number = 2500;
const A_WHILE: { timeout: number } = { timeout: 4000 };

describe('onlyWindow', () => {
  let first: HTMLElement;
  let restarts: number;

  const restart = (): void => {
    restarts++;
  };
  /** Another window takes the lock, whoever has it; gives back how to close that window. */
  const anotherWindow = (): Promise<() => void> =>
    new Promise((resolve) => {
      navigator.locks
        .request(
          LOCK,
          { steal: true },
          () =>
            new Promise<void>((close) => {
              resolve(close);
            }),
        )
        .catch(() => undefined);
    });

  beforeEach(() => {
    restarts = 0;
    first = document.createElement('main');
    first.innerHTML = '<h1>Sidi Barrani</h1><p>Gleich geht es los …</p>';
    document.body.append(first);
  });

  afterEach(async () => {
    (await anotherWindow())();
    first.remove();
  });

  it('should let the app begin when no other window plays', async () => {
    await onlyWindow(first, restart);

    expect(first.textContent).toContain('Gleich geht es los …');
    expect(restarts).toBe(0);
  });

  it('should wait for the page before, which gives the lock back a little later', async () => {
    const close = await anotherWindow();
    setTimeout(close, 100);

    await onlyWindow(first, restart);

    expect(first.textContent).toContain('Gleich geht es los …');
  });

  it('should give the lock back when one leaves the page, and not take that for another window', async () => {
    const isHeld = async (): Promise<boolean> => ((await navigator.locks.query()).held ?? []).some(({ name }) => name === LOCK);
    await onlyWindow(first, restart);
    const before: boolean = await isHeld();

    window.dispatchEvent(new PageTransitionEvent('pagehide', { persisted: true }));

    await expect.poll(isHeld).toBe(false);
    expect(before).toBe(true);
    expect(restarts).toBe(0);
  });

  it('should say that the game is open in another window, and go on here when somebody wants it', async () => {
    await anotherWindow();

    const here: Promise<void> = onlyWindow(first, restart);

    await expect.element(page.getByText('Das Spiel ist schon in einem anderen Fenster offen.'), A_WHILE).toBeVisible();
    await press(page.getByRole('button', { name: 'Hier weiterspielen' }));
    await expect(here).resolves.toBeUndefined();
  });

  it('should start anew when a new version takes over in the other window, but after that one', async () => {
    const restartOfThisOne = vi.fn();
    await anotherWindow();
    void onlyWindow(first, restartOfThisOne);
    await expect.element(page.getByRole('button', { name: 'Hier weiterspielen' }), A_WHILE).toBeVisible();

    navigator.serviceWorker.dispatchEvent(new Event('controllerchange'));
    const atOnce: number = restartOfThisOne.mock.calls.length;

    await expect.element(page.getByRole('button', { name: 'Hier weiterspielen' })).toBeDisabled();
    await expect.poll(() => restartOfThisOne.mock.calls.length, A_WHILE).toBe(1);
    expect(atOnce, 'there somebody has just touched it').toBe(0);
  });

  it('should not start anew for a new version once it plays here', async () => {
    await anotherWindow();
    const here: Promise<void> = onlyWindow(first, restart);
    await expect.element(page.getByRole('button', { name: 'Hier weiterspielen' }), A_WHILE).toBeVisible();
    await press(page.getByRole('button', { name: 'Hier weiterspielen' }));
    await here;

    navigator.serviceWorker.dispatchEvent(new Event('controllerchange'));
    await new Promise((resolve) => setTimeout(resolve, LONGER_THAN_IT_WAITS_MS));

    expect(restarts).toBe(0);
  });

  it('should start anew when another window takes over', async () => {
    await onlyWindow(first, restart);

    await anotherWindow();

    await expect.poll(() => restarts).toBe(1);
  });
});
