import { Locator } from '@playwright/test';
import { fill } from '../src/app/texts/fill';
import { TEXTS } from '../src/app/texts/texts';
import { expect, Person, test } from './fixtures';
import { SetupPage } from './pages/setup.page';
import { TablePage } from './pages/table.page';

const DOUBLED: RegExp = new RegExp(`${TEXTS.calls.doubled.Sidi}|${TEXTS.calls.doubled.SidiAndBarrani}`);

/** Anna opens a table, Beat follows her link and sits next to her, two AIs fill it up: Anna and Beat are opponents. */
async function meet(anna: Person, beat: Person): Promise<[TablePage, TablePage]> {
  const setup: SetupPage = await anna.lobby.openRoom();
  const invited: SetupPage = await beat.lobby.follow(setup.link);
  await invited.sit();
  await expect(setup.seatOf('Beat')).toBeVisible();
  await setup.fillWithAi();
  await setup.getReady();
  await invited.getReady();

  return Promise.all([setup.start(), invited.start()]);
}

test('one person plays a round against three AIs', async ({ anna }) => {
  const table: TablePage = await anna.lobby.playAlone();

  await table.playRound();

  await expect(table.result).toContainText(new RegExp(`${TEXTS.result.roundWon}|${TEXTS.result.roundLost}|${TEXTS.result.nobodyBid}`));
  await expect(table.clearTrick).toBeHidden();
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

test('somebody who comes later finds the way back and plays from the next deal on', async ({ anna, beat }) => {
  const annas: TablePage = await anna.lobby.playAlone();
  const link: string = anna.page.url();
  const invited: SetupPage = await beat.lobby.follow(link);
  await expect(beat.page.getByRole('heading', { name: fill(TEXTS.setup.invitation, { names: 'Anna' }) })).toBeVisible();

  await invited.takeOver();
  await beat.lobby.goOn();
  await expect(beat.page).toHaveURL(link);
  await annas.playRound();
  await annas.goOn();

  await Promise.all([invited.start(), expect(annas.hand.getByRole('button')).toHaveCount(9)]);
});

test('the last trick can be looked at while the next one is played', async ({ anna }) => {
  const table: TablePage = await anna.lobby.playAlone();
  await table.playUntil(table.lastTrick, 'bid');

  const lastTrick: Locator = await table.lookAtLastTrick();

  await expect(lastTrick.getByRole('img')).toHaveCount(4);
});
