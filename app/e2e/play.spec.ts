import { Locator } from '@playwright/test';
import { fill } from '../src/app/texts/fill';
import { CARD_NAMES, TEXTS } from '../src/app/texts/texts';
import { expect, Person, test } from './fixtures';
import { SetupPage } from './pages/setup.page';
import { TablePage } from './pages/table.page';

const DOUBLED: RegExp = new RegExp(`${TEXTS.calls.doubled.Sidi}|${TEXTS.calls.doubled.SidiAndBarrani}`);
/** The half for playing alone starts its tables anew with every page, which takes a busy computer a while. */
const A_WHILE: { timeout: number } = { timeout: 60_000 };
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

test('one person plays a round against three AIs', async ({ anna }) => {
  const table: TablePage = await playWithAis(anna);

  await table.playRound();

  await expect(table.result).toContainText(RESULT);
  await expect(table.clearTrick).toBeHidden();
});

test('one person plays with Swiss cards, in their words, and changes the deck in the middle of the round', async ({ anna }) => {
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

test('a whole game can be played again, and its rules are still there the next time', async ({ anna }) => {
  test.slow();
  await anna.start.chooseShortGame();
  const table: TablePage = await playWithAis(anna);

  await table.playUntil(table.again);
  await table.again.click();
  await expect(table.hand.getByRole('button')).toHaveCount(9);
  await table.leave();

  await expect(anna.page.getByText(fill(TEXTS.start.choice.Beginner, { rules: TEXTS.start.rules.Custom }))).toBeVisible();
});

test('a Sidi is seen by everybody and stays until the round is written down', async ({ anna, beat }) => {
  test.slow();
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);

  await Promise.all([annas.playUntil(annas.doubled, 'bid'), beats.playUntil(beats.doubled, 'sidi')]);

  const played: string = (await beats.head.getByRole('img').getAttribute('aria-label')) ?? '';
  await expect(annas.head.getByRole('img', { name: played })).toBeVisible();
  await Promise.all([annas.playRound(), beats.playRound()]);
  await expect(annas.result).toContainText(DOUBLED);
  await expect(beats.doubled).toBeVisible();
});

test('the table counts along for everybody once one of them wants that', async ({ anna, beat }) => {
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);
  await expect(beats.count).toBeHidden();

  await annas.countAlong();

  await expect(beats.announced(fill(TEXTS.table.startsCounting, { name: anna.name }))).toBeVisible();
  await expect(annas.count).toBeVisible();
  await expect(beats.count).toBeVisible();
});

test('somebody who comes later with the code is announced, and plays from the next deal on', async ({ anna, beat }) => {
  test.slow();
  const setup: SetupPage = await anna.start.openTable(anna.name);
  await setup.chooseNoDoubling();
  await setup.begin();
  const annas: TablePage = await setup.start();

  const invited: SetupPage = await beat.start.enterCode(setup.code.toLowerCase());
  await expect(beat.page.getByRole('heading', { name: fill(TEXTS.setup.invitation, { names: anna.name }) })).toBeVisible();
  await invited.sit(beat.name);
  await expect(annas.announced(fill(TEXTS.table.comes, { name: beat.name }))).toBeVisible();
  await annas.playRound();
  await annas.goOn();

  await Promise.all([invited.start(), expect(annas.hand.getByRole('button')).toHaveCount(9)]);
});

test('whoever leaves lands on the start page, and the others see that an AI goes on', async ({ anna, beat }) => {
  const [annas, beats]: [TablePage, TablePage] = await meet(anna, beat);

  await beats.leave();

  await expect(beat.page).toHaveURL('/');
  await expect(beat.start.openTableOf(TEXTS.start.friends)).toBeVisible();
  await expect(annas.announced(fill(TEXTS.table.goes, { name: beat.name }))).toBeVisible();
});

test('the game alone and the one with friends are one tap apart, and both go on where they were', async ({ anna }) => {
  test.slow();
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

test('a code leads to the table of the others, also from the half for playing alone', async ({ anna, beat }) => {
  test.slow();
  const setup: SetupPage = await anna.start.openTable(anna.name);
  await beat.page.goto('./app/');
  // Whoever leaves earlier breaks off what is still coming, and WebKit notes every file of that as an error.
  await expect(beat.page.getByText(TEXTS.offline.stored)).toBeVisible(A_WHILE);

  await (await beat.start.enterCode(setup.code)).sit(beat.name);

  await expect(setup.seatOf(beat.name)).toBeVisible();
});

test('a table is on the start page of the others once somebody wants that', async ({ anna, beat }, { project }) => {
  // The other devices play on the same server at the same time.
  const name: string = `Anna ${project.name}`;
  const setup: SetupPage = await anna.start.openTable(name);
  await expect(beat.start.openTableOf(name)).toBeHidden();

  await setup.showOnStartPage();
  await beat.start.openTableOf(name).click();

  await (await SetupPage.of(beat.page)).sit(beat.name);
  await expect(setup.seatOf(beat.name)).toBeVisible();
});

test('the settings begin with their title, however far down somebody was on the start page', async ({ anna }) => {
  // A phone on its side: one has to scroll to reach them.
  await anna.page.setViewportSize({ width: 640, height: 320 });

  await anna.start.openSettings();

  await expect(anna.page.getByRole('heading', { name: TEXTS.settings.title })).toBeInViewport();
});

test('the secret that keeps a seat never travels without HTTPS and is hidden from every script', async ({ anna, baseURL }) => {
  await anna.start.openTable(anna.name);

  const [cookie] = await anna.page.context().cookies();

  expect(cookie).toMatchObject({ secure: baseURL?.startsWith('https:'), httpOnly: true, sameSite: 'Lax' });
});

test('the last trick can be looked at while the next one is played', async ({ anna }) => {
  const table: TablePage = await playWithAis(anna);
  await table.playUntil(table.lastTrick, 'bid');

  const lastTrick: Locator = await table.lookAtLastTrick();

  await expect(lastTrick.getByRole('img')).toHaveCount(4);
});
