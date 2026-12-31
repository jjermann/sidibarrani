import { Browser, ConsoleMessage, expect, Page, test as base } from '@playwright/test';
import { LobbyPage } from './pages/lobby.page';

/** A person with a browser of their own, in the lobby, their name already written. */
export interface Person {
  readonly page: Page;
  readonly lobby: LobbyPage;
}

// A refused command is no error: somebody was faster, and the app says so.
const REFUSED: string = 'status of 409';

/** Everything the page reports from now on, although nobody would see it. */
function errorsOf(page: Page): string[] {
  const errors: string[] = [];
  page.on('pageerror', (error: Error) => errors.push(error.message));
  page.on('console', (message: ConsoleMessage) => {
    if (message.type() === 'error' && !message.text().includes(REFUSED)) {
      errors.push(message.text());
    }
  });

  return errors;
}

async function arrive(browser: Browser, name: string, use: (person: Person) => Promise<void>): Promise<void> {
  const page: Page = await (await browser.newContext()).newPage();
  const errors: string[] = errorsOf(page);
  const lobby: LobbyPage = new LobbyPage(page);
  await lobby.open(name);

  await use({ page, lobby });

  await page.context().close();
  expect(errors, `Hidden errors on the page of ${name}`).toEqual([]);
}

export const test = base.extend<{ anna: Person; beat: Person }>({
  anna: async ({ browser }, use) => arrive(browser, 'Anna', use),
  beat: async ({ browser }, use) => arrive(browser, 'Beat', use),
});

export { expect } from '@playwright/test';
