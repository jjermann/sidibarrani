import { Browser, ConsoleMessage, expect, Page, test as base } from '@playwright/test';
import { StartPage } from './pages/start.page';

/** A person with a browser of their own, on the start page for the first time. */
export interface Person {
  readonly name: string;
  readonly page: Page;
  readonly start: StartPage;
}

// A refused command is no error: somebody was faster, and the app says so.
const REFUSED: string = 'status of 409';

/** Everything the page reports from now on, although nobody would see it. What the browser refuses by the page policy is part of it. */
function errorsOf(page: Page, unanswered: string | null): string[] {
  const errors: string[] = [];
  page.on('pageerror', (error: Error) => errors.push(error.message));
  page.on('console', (message: ConsoleMessage) => {
    const isExpected: boolean = message.text().includes(REFUSED) || (unanswered !== null && message.location().url.endsWith(unanswered));

    if (message.type() === 'error' && !isExpected) {
      errors.push(message.text());
    }
  });

  return errors;
}

async function arrive(browser: Browser, name: string, unanswered: string | null, use: (person: Person) => Promise<void>): Promise<void> {
  const page: Page = await (await browser.newContext()).newPage();
  const errors: string[] = errorsOf(page, unanswered);
  const start: StartPage = new StartPage(page);
  await start.open();

  await use({ name, page, start });

  await page.context().close();
  expect(errors, `Hidden errors on the page of ${name}`).toEqual([]);
}

export const test = base.extend<{ anna: Person; beat: Person; unanswered: string | null }>({
  /** The end of an address where nobody answers on this host, and that is as it should be. A browser notes it as an error. */
  unanswered: [null, { option: true }],
  anna: async ({ browser, unanswered }, use) => arrive(browser, 'Anna', unanswered, use),
  beat: async ({ browser, unanswered }, use) => arrive(browser, 'Beat', unanswered, use),
});

export { expect } from '@playwright/test';
