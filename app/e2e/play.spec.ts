import { Locator } from '@playwright/test';
import { existsSync } from 'node:fs';
import { join } from 'node:path';
import { fill } from '../src/app/texts/fill';
import { CARD_NAMES, TEXTS } from '../src/app/texts/texts';
import { expect, Person, test } from './fixtures';
import { SetupPage } from './pages/setup.page';
import { TablePage } from './pages/table.page';

const DOUBLED: RegExp = new RegExp(`${TEXTS.calls.doubled.Sidi}|${TEXTS.calls.doubled.SidiAndBarrani}`);
/** The offline half starts its tables anew with every page, which takes a busy computer a while. */
const A_WHILE: { timeout: number } = { timeout: 60_000 };
/** A finished site has both halves. This working copy only has the offline one once `./check.sh offline` has built it. */
const HAS_OFFLINE: boolean = process.env['E2E_BASE_URL'] !== undefined || existsSync(join(__dirname, '../../artifacts/offline'));
const NO_OFFLINE: string = 'The offline half is not built here: ./check.sh offline';
/** What stands over a result. One round can win the whole game, for example a doubled General. */
const RESULT: RegExp = new RegExp(
  [TEXTS.result.roundWon, TEXTS.result.roundLost, TEXTS.result.nobodyBid, TEXTS.result.won, TEXTS.result.lost].join('|'),
);

/** Anna opens a table, Beat follows her link and sits next to her, two AIs play with them: Anna and Beat are opponents. */
async function meet(anna: Person, beat: Person): Promise<[TablePage, TablePage]> {
  const setup: SetupPage = await anna.start.openTable(anna.name);
  const invited: SetupPage = await beat.start.follow(setup.link);
  await invited.sit(beat.name);
  await expect(setup.seatOf(beat.name)).toBeVisible();
  await setup.begin();
  await invited.begin();

  return Promise.all([setup.start(), invited.start()]);
}

/** Nobody else has come to the table for friends, so Anna begins with three AIs. */
async function playWithAis({ name, start }: Person): Promise<TablePage> {
  const setup: SetupPage = await start.openTable(name);
  await setup.begin();

  return setup.start();
}

test('should lead through a round to its result when one person plays with three AIs', async ({ anna }) => {
  const table: TablePage = await playWithAis(anna);

  await table.playRound();

  await expect(table.result).toContainText(RESULT);
  await expect(table.clearTrick).toBeHidden();
});

test('should name the suits as the chosen deck does, also when it changes in the middle of a round', async ({ anna }) => {
  const namedBy = (names: Record<string, string>): RegExp => new RegExp(Object.values(names).join('|'));
  await anna.start.chooseDeck('Deutschschweizer Karten');
  const table: TablePage = await playWithAis(anna);
  await table.playUntil(table.lastTrick, 'bid');

  const swiss: string[] = await table.words();
  await table.chooseDeck('Französische Jasskarten');
  const french: string[] = await table.words();
  await table.playRound();

  expect(swiss.length).toBeGreaterThan(1);
  expect(swiss.filter((words: string) => !namedBy(CARD_NAMES.Swiss.types).test(words))).toEqual([]);
  expect(french.filter((words: string) => !namedBy(CARD_NAMES.French.types).test(words))).toEqual([]);
  await expect(table.result).toBeVisible();
});

test('should begin again with everybody, also whoever has waited, when a game is over, and keep its rules for the next time', async ({
  anna,
  beat,
}) => {
  await anna.start.chooseShortGame();
  const setup: SetupPage = await anna.start.openTable(anna.name);
  await setup.begin();
  const annas: TablePage = await setup.start();

  const waiting: SetupPage = await beat.start.enterCode(setup.code.toLowerCase());
  await expect(beat.page.getByRole('heading', { name: TEXTS.common.running })).toBeVisible();
  await annas.playUntil(annas.again);
  await waiting.sit(beat.name);
  await expect(annas.announced(fill(TEXTS.table.comes, { name: beat.name }))).toBeVisible();
  await annas.again.click();
  await waiting.begin();
  await Promise.all([waiting.start(), expect(annas.hand.getByRole('button')).toHaveCount(9)]);
  await annas.leave();

  await expect(anna.page.getByText(fill(TEXTS.start.choice.Beginner, { rules: TEXTS.start.rules.Custom }))).toBeVisible();
});

test('should show a Sidi to everybody until the round is written down', async ({ anna, beat }) => {
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);

  await Promise.all([annas.playUntil(annas.doubled, 'bid'), beats.playUntil(beats.doubled, 'sidi')]);

  const played: string = (await beats.head.getByRole('img').getAttribute('aria-label')) ?? '';
  await expect(annas.head.getByRole('img', { name: played })).toBeVisible();
  await Promise.all([annas.playRound(), beats.playRound()]);
  await expect(annas.result).toContainText(DOUBLED);
  await expect(beats.doubled).toBeVisible();
});

test('should count along for everybody when one of them wants that', async ({ anna, beat }) => {
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);
  await expect(beats.count).toBeHidden();

  await annas.countAlong();

  await expect(beats.announced(fill(TEXTS.table.startsCounting, { name: anna.name }))).toBeVisible();
  await expect(annas.count).toBeVisible();
  await expect(beats.count).toBeVisible();
});

test('should lead to the start page when somebody leaves, and tell the others that an AI goes on', async ({ anna, beat }) => {
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);

  await beats.leave();

  await expect(beat.page).toHaveURL('/');
  await expect(beat.start.openTableOf(TEXTS.start.friends)).toBeVisible();
  await expect(annas.announced(fill(TEXTS.table.goes, { name: beat.name }))).toBeVisible();
});

test('should go on where each game was when somebody changes between playing alone and with friends', async ({ anna }) => {
  test.skip(!HAS_OFFLINE, NO_OFFLINE);

  const swiss: RegExp = new RegExp(Object.values(CARD_NAMES.Swiss.types).join('|'));
  await anna.start.chooseDeck('Deutschschweizer Karten');
  const alone: TablePage = await anna.start.playAlone();
  const addressAlone: string = anna.page.url();

  // One step back is the start page of this half. Nothing begins there by itself any more, also when it is loaded anew.
  await anna.page.goBack();
  await expect(anna.page.getByText(TEXTS.offline.stored)).toBeVisible(A_WHILE);
  await anna.page.reload();
  await expect(anna.start.aloneAgain).toContainText(fill(TEXTS.start.score, { us: 0, them: 0 }), A_WHILE);
  await anna.start.aloneAgain.click();
  await alone.playUntil(alone.handOf(8));
  const cards: string[] = await alone.cards();
  await alone.goHome();
  const friends: TablePage = await playWithAis(anna);
  const cardsAmongFriends: string[] = await friends.cards();
  const addressAmongFriends: string = anna.page.url();
  await friends.goHome();

  await anna.start.open();
  await expect(anna.start.friendsAgain).toContainText(TEXTS.start.nobodyElse);
  await anna.start.aloneAgain.click();
  await expect(anna.page).toHaveURL(addressAlone, A_WHILE);
  await expect.poll(() => alone.cards(), A_WHILE).toEqual(cards);
  await alone.goHome();
  await anna.start.friendsAgain.click();
  await expect(anna.page).toHaveURL(addressAmongFriends);
  await expect.poll(() => friends.cards()).toEqual(cardsAmongFriends);
  expect([...cards, ...cardsAmongFriends].filter((card: string) => !swiss.test(card))).toEqual([]);
});

test('should lead to the table of the others when somebody types its code, also in the offline half', async ({ anna, beat }) => {
  test.skip(!HAS_OFFLINE, NO_OFFLINE);

  const setup: SetupPage = await anna.start.openTable(anna.name);
  await beat.page.goto('./app/');
  // Whoever leaves earlier breaks off what is still coming, and WebKit notes every file of that as an error.
  await expect(beat.page.getByText(TEXTS.offline.stored)).toBeVisible(A_WHILE);

  await (await beat.start.enterCode(setup.code)).sit(beat.name);

  await expect(setup.seatOf(beat.name)).toBeVisible();
});

test('should list a table on the start page of the others when somebody wants that', async ({ anna, beat }, { project }) => {
  // The other devices play on the same server at the same time.
  const name: string = `Anna ${project.name}`;
  const setup: SetupPage = await anna.start.openTable(name);
  await expect(beat.start.openTableOf(name)).toBeHidden();

  await setup.showOnStartPage();
  await beat.start.openTableOf(name).click();

  await (await SetupPage.of(beat.page)).sit(beat.name);
  await expect(setup.seatOf(beat.name)).toBeVisible();
});

test('should show the title of the settings when somebody was far down on the start page', async ({ anna }) => {
  // A phone on its side: one has to scroll to reach them.
  await anna.page.setViewportSize({ width: 640, height: 320 });

  await anna.start.openSettings();

  await expect(anna.page.getByRole('heading', { name: TEXTS.settings.title })).toBeInViewport();
});

test('should hide the secret that keeps a seat from every script and every way without HTTPS', async ({ anna, baseURL }) => {
  await anna.start.openTable(anna.name);

  const [cookie] = await anna.page.context().cookies();

  expect(cookie).toMatchObject({ secure: baseURL?.startsWith('https:'), httpOnly: true, sameSite: 'Lax' });
});

test('should show the last trick while the next one is played', async ({ anna }) => {
  const table: TablePage = await playWithAis(anna);
  await table.playUntil(table.lastTrick, 'bid');

  const lastTrick: Locator = await table.lookAtLastTrick();

  await expect(lastTrick.getByRole('img')).toHaveCount(4);
});
