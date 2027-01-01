import { Locator, Page } from '@playwright/test';
import { createHash } from 'node:crypto';
import { existsSync } from 'node:fs';
import { cp, mkdtemp, readdir, readFile, rename, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fill } from '../src/app/texts/fill';
import { CARD_NAMES, TEXTS } from '../src/app/texts/texts';
import { FileServer } from './file-server';
import { expect, test as base } from './fixtures';
import { SetupPage } from './pages/setup.page';
import { StartPage } from './pages/start.page';
import { TablePage } from './pages/table.page';

/** The version for the phone, where `docker build -f Dockerfile.offline --output artifacts/phone .` puts it. */
const BUILT: string = join(__dirname, '../../artifacts/phone');
/** The files of the first published version (commit ebede03), as they stood on GitHub Pages. They are not in git. */
const FIRST_VERSION: string = join(__dirname, '../../artifacts/first-version');
const NEXT_SCRIPT: string = 'main-NEXT.js';
/** The tables start anew with every page, which takes a busy computer a while. */
const A_WHILE: { timeout: number } = { timeout: 60_000 };

const rewrite = async (file: string, change: (text: string) => string): Promise<void> =>
  writeFile(file, change(await readFile(file, 'utf8')));

const test = base.extend<{ caching: string; files: FileServer }, { nextVersion: string }>({
  /** What a browser may keep by itself: nothing, or it would hide what the page has forgotten to keep. */
  caching: ['no-store', { option: true }],
  files: async ({ caching }, use) => {
    const files: FileServer = await FileServer.start(BUILT, caching);
    await use(files);
    await files.stop();
  },
  baseURL: async ({ files }, use) => use(files.address),
  /** What the next build would bring: a script with another name, and a start page that asks for it. */
  nextVersion: [
    // eslint-disable-next-line no-empty-pattern -- Playwright wants to read here what a fixture needs, also if that is nothing.
    async ({}, use) => {
      const folder: string = await mkdtemp(join(tmpdir(), 'sidibarrani-'));
      await cp(BUILT, folder, { recursive: true });
      const script: string = (await readdir(folder)).find((name: string) => name.startsWith('main-')) ?? '';
      await rename(join(folder, script), join(folder, NEXT_SCRIPT));

      const sumOf = async (file: string): Promise<string> =>
        `sha256-${createHash('sha256')
          .update(await readFile(join(folder, file)))
          .digest('base64')}`;
      const before: string = await sumOf('index.html');
      await rewrite(join(folder, 'index.html'), (text: string) => text.replaceAll(script, NEXT_SCRIPT));
      const after: string = await sumOf('index.html');
      await rewrite(join(folder, 'sw.js'), (text: string) =>
        text
          .replaceAll(script, NEXT_SCRIPT)
          .replaceAll(before, after)
          .replace(/(?<=\$\{OURS\})\w+/, 'next'),
      );

      await use(folder);
      await rm(folder, { recursive: true });
    },
    { scope: 'worker' },
  ],
});

test.skip(!existsSync(BUILT), 'The version for the phone is not built.');
test.slow();

/** The tables have started and everything is stored. */
const arrived = (page: Page): Promise<void> => expect(page.getByText(TEXTS.offline.stored)).toBeVisible(A_WHILE);
/** As if the app came into view again: then it looks for a new version. */
const comeIntoView = (page: Page): Promise<boolean> => page.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
const isNextVersionStored = (page: Page): Promise<boolean> =>
  page.evaluate(async () => (await navigator.serviceWorker.ready).waiting !== null);
const nextScript = (page: Page): Locator => page.locator(`script[src="${NEXT_SCRIPT}"]`);
const update = (page: Page): Locator => page.getByRole('button', { name: TEXTS.offline.update });
/** The head of the table without the target: on a phone that makes room for a Sidi, which the first version did not do yet. */
const headOf = async (table: TablePage): Promise<string> => (await table.head.innerText()).replace(/Ziel\s+\d+\s+/, '');

test('a game alone goes on without internet where it was left', async ({ anna, files }) => {
  await arrived(anna.page);
  const table: TablePage = await anna.start.playAlone();
  await table.playUntil(table.lastTrick, 'bid');
  const cards: string[] = await table.cards();

  await files.stop();
  await anna.page.reload();

  await expect.poll(() => table.cards(), A_WHILE).toEqual(cards);
  await table.playUntil(table.handOf(cards.length - 1));
});

test('rules, strength and cards can be chosen without internet, and nobody offers friends', async ({ anna, files }) => {
  await arrived(anna.page);
  await files.stop();

  await expect(anna.page.getByRole('button', { name: TEXTS.start.friends })).toBeDisabled();
  await expect(anna.page.getByText(TEXTS.start.noFriends)).toBeVisible();
  await anna.start.chooseDeck('Deutschschweizer Karten');
  const setup: SetupPage = await anna.start.setUpAlone();
  await setup.chooseShortGame();
  await setup.begin();
  const table: TablePage = await setup.start();

  const swiss: RegExp = new RegExp(Object.values(CARD_NAMES.Swiss.types).join('|'));
  await expect.poll(async () => (await table.cards()).filter((card: string) => swiss.test(card)).length).toBe(9);
  await table.leave();
  await expect(anna.page.getByText(fill(TEXTS.start.choice.Beginner, { rules: TEXTS.start.rules.Custom }))).toBeVisible();
});

test('tables that miss one of their files say so, and start with the next try', async ({ page, files }) => {
  const names: string[] = await readdir(join(BUILT, 'tables'));
  const start: StartPage = new StartPage(page);

  files.missing = `tables/${names.find((name: string) => name.startsWith('SidiBarrani.Game.')) ?? ''}`;
  await start.open();
  await start.alone.click();
  await expect(page.getByText(TEXTS.errors.unexpected)).toBeVisible(A_WHILE);
  await expect(start.alone).toBeEnabled(A_WHILE);
  files.missing = null;

  await start.playAlone();
});

test('one swipe back to a table that was left does not cost the running game', async ({ anna }) => {
  const first: TablePage = await anna.start.playAlone();
  await first.leave();
  const second: TablePage = await anna.start.playAlone();
  const cards: string[] = await second.cards();

  await anna.page.goBack();
  await anna.page.goBack();
  await expect(anna.page.getByText(TEXTS.refusals.RoomNotFound)).toBeVisible(A_WHILE);
  await anna.page.getByRole('button', { name: TEXTS.common.toStart }).click();
  await anna.start.aloneAgain.click();

  await expect.poll(() => second.cards(), A_WHILE).toEqual(cards);
});

test.describe('on GitHub Pages, where a browser may keep every file for ten minutes', () => {
  test.use({ caching: 'max-age=600' });

  test('a new version waits for a touch on the start page, and the game goes on with it', async ({ anna, files, nextVersion }) => {
    await arrived(anna.page);
    await anna.page.evaluate(() => caches.open('another app at the same address'));
    const table: TablePage = await anna.start.playAlone();
    const cards: string[] = await table.cards();

    // For some minutes one server hands out the new script and another one still the old start page, which asks for the old script.
    files.late = { name: 'index.html', folder: BUILT };
    files.folder = nextVersion;
    files.asked.length = 0;
    await comeIntoView(anna.page);
    await expect.poll(() => files.asked.includes('index.html'), A_WHILE).toBe(true);
    await expect.poll(() => anna.page.evaluate(async () => (await navigator.serviceWorker.ready).installing === null), A_WHILE).toBe(true);
    expect(await isNextVersionStored(anna.page)).toBe(false);
    files.late = null;
    await comeIntoView(anna.page);
    await expect.poll(() => isNextVersionStored(anna.page), A_WHILE).toBe(true);
    expect(await table.cards()).toEqual(cards);

    await table.goHome();
    await expect(anna.page.getByText(TEXTS.offline.newVersion.ready)).toBeVisible();
    await expect(nextScript(anna.page)).not.toBeAttached();
    await update(anna.page).click();
    await expect(nextScript(anna.page)).toBeAttached(A_WHILE);
    await anna.start.aloneAgain.click();
    await expect.poll(() => table.cards(), A_WHILE).toEqual(cards);
    expect(await anna.page.evaluate(() => caches.has('another app at the same address'))).toBe(true);
  });

  test('a new version that nobody wanted is there with the next start', async ({ anna, files, nextVersion }) => {
    await arrived(anna.page);
    files.folder = nextVersion;
    await comeIntoView(anna.page);
    await expect(update(anna.page)).toBeVisible(A_WHILE);

    const nextStart: Page = await anna.page.context().newPage();
    await anna.page.close();
    await new StartPage(nextStart).open();

    await expect(nextScript(nextStart)).toBeAttached(A_WHILE);
    await expect(update(nextStart)).toBeHidden();
  });

  test('where somebody saves data, a new version comes only when they want it', async ({ anna, files, nextVersion }) => {
    await arrived(anna.page);
    await anna.page.addInitScript(() => {
      Object.defineProperty(Navigator.prototype, 'connection', { get: () => ({ saveData: true }) });
    });
    await anna.page.reload();
    files.folder = nextVersion;
    await comeIntoView(anna.page);
    await expect(anna.page.getByText(TEXTS.offline.newVersion.available)).toBeVisible(A_WHILE);
    expect(files.asked).not.toContain(NEXT_SCRIPT);

    await update(anna.page).click();

    await expect(nextScript(anna.page)).toBeAttached(A_WHILE);
  });

  test('an app that no longer starts gets the next version, also where somebody saved data', async ({ page, files, nextVersion }) => {
    const aMonthAgo: string = String(Date.now() - 31 * 24 * 60 * 60 * 1000);
    await page.goto('./');
    await arrived(page);
    // From a page beside the app, which renews the note whenever it can.
    await page.goto('./icon.svg');
    await page.evaluate(async (then) => (await caches.open('sidibarrani-asks')).put('note', new Response(then)), aMonthAgo);
    // The lock is the first thing it asks for, and now that breaks it.
    await page.addInitScript(() => {
      Object.defineProperty(Navigator.prototype, 'locks', { value: null });
    });
    files.folder = nextVersion;

    // It comes during one visit and is there with the next one, once the app was closed.
    await expect(async () => {
      await page.goto('about:blank');
      await page.goto('./');
      await expect(nextScript(page)).toBeAttached();
    }).toPass(A_WHILE);
  });

  test('a phone with the first version gets this one by itself, and the same cards are still in the hand', async ({ page, files }) => {
    test.skip(!existsSync(FIRST_VERSION), 'The files of the first version are not here.');
    files.folder = FIRST_VERSION;
    await page.goto('./');
    await expect(page.getByText('Ab jetzt kannst du auch ohne Internet spielen.')).toBeVisible(A_WHILE);
    await page.getByLabel('Dein Name').fill('Anna');
    await page.getByLabel('Kartenbild').selectOption('french-bellot');
    await page.getByRole('button', { name: 'Allein gegen KI' }).click();
    const table: TablePage = await TablePage.of(page);
    await table.playUntil(table.lastTrick, 'bid');
    const cards: string[] = await table.cards();
    const head: string = await headOf(table);

    files.folder = BUILT;
    await comeIntoView(page);
    await expect.poll(() => isNextVersionStored(page), A_WHILE).toBe(true);
    expect(await table.cards()).toEqual(cards);
    await page.goBack();

    const start: StartPage = new StartPage(page);
    await start.aloneAgain.click(A_WHILE);
    await expect.poll(() => table.cards(), A_WHILE).toEqual(cards);
    expect(await headOf(table)).toBe(head);
    await table.playUntil(table.handOf(cards.length - 1));
    await table.goHome();
    await page.getByText(TEXTS.settings.title).click();
    await expect(page.getByRole('button', { name: TEXTS.settings.deck })).toContainText('Pokerkarten');
  });
});
