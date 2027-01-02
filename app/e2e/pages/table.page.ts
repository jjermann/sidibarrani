import { Dialog, expect, Locator, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { takeDeck } from './deck-sheet';

const CARDS_PER_HAND: number = 9;
const ENABLED: { disabled: false } = { disabled: false };
const NEXT_LOOK_MS: number = 1000;
/** On the first visit to the offline half everything comes at once, and the pictures of the cards wait for their turn. */
const ALL_PICTURES: { timeout: number } = { timeout: 30_000 };

/** What somebody does before anything else, whenever it is possible. */
export type Wish = 'bid' | 'sidi' | null;

/** The table during a game, as one person sees and touches it. */
export class TablePage {
  /** What counts: the score and the highest bid. */
  public readonly head: Locator;
  /** The stamp of a Sidi or Barrani beside the bid. */
  public readonly doubled: Locator;
  /** The card points, where the table counts along. */
  public readonly count: Locator;
  public readonly felt: Locator;
  public readonly hand: Locator;
  public readonly bidding: Locator;
  public readonly result: Locator;
  public readonly clearTrick: Locator;
  public readonly lastTrick: Locator;
  /** After a game, and only then. */
  public readonly again: Locator;
  private readonly menu: Locator;
  private readonly leaveIt: Locator;
  private readonly bid: Locator;
  /** One button that wants two taps: it changes its name after the first. */
  private readonly sidi: Locator;
  private readonly nextRound: Locator;
  private readonly playable: Locator;
  private readonly tapAgain: Locator;

  private constructor(
    private readonly page: Page,
    private readonly isTouch: boolean,
  ) {
    this.head = page.getByRole('banner');
    this.doubled = this.head
      .getByText(new RegExp(`${TEXTS.calls.doubled.Sidi}|${TEXTS.calls.doubled.SidiAndBarrani}`))
      .filter({ visible: true });
    this.count = page.getByRole('img', { name: new RegExp(`^${TEXTS.result.lines.CardPoints}`) });
    this.felt = page.getByRole('main');
    this.hand = page.getByRole('group', { name: TEXTS.table.hand });
    this.bidding = page.getByRole('group', { name: TEXTS.table.bidding });
    this.result = page.getByRole('dialog');
    this.clearTrick = page.getByRole('button', {
      name: new RegExp(`^(${TEXTS.table.clearYours}|${TEXTS.table.clearOf.replace('{name}', '.+')})$`),
    });
    this.lastTrick = page.getByRole('button', { name: TEXTS.table.lastTrick });
    this.again = this.result.getByRole('button', { name: TEXTS.result.again });
    this.menu = page.getByRole('button', { name: TEXTS.table.menu });
    this.leaveIt = this.bidding.getByRole('button', { name: new RegExp(`^(${TEXTS.calls.Pass}|${TEXTS.calls.Nothing})$`), ...ENABLED });
    this.bid = this.bidding.getByRole('button', { name: new RegExp(`^${TEXTS.table.bid.replace('{bid}', '.+')}$`), ...ENABLED }).last();
    this.sidi = this.bidding.getByRole('button', { name: new RegExp(`^(${TEXTS.calls.saySidi}|${TEXTS.calls.sayAgain})$`), ...ENABLED });
    this.nextRound = this.result.getByRole('button', { name: TEXTS.result.next });
    this.playable = this.hand.getByRole('button', ENABLED);
    this.tapAgain = page.getByText(TEXTS.table.tapAgain.replace('{card}', ''));
  }

  public static async of(page: Page): Promise<TablePage> {
    // The way here may lead to the other half of the app, and a page that is about to go answers no question.
    await page.getByRole('group', { name: TEXTS.table.hand }).waitFor();
    const table: TablePage = new TablePage(page, await page.evaluate(() => !matchMedia('(hover: hover)').matches));
    await expect.poll(async () => (await table.cards()).length, ALL_PICTURES).toBe(CARDS_PER_HAND);

    return table;
  }

  /** The names of the cards in the hand, as far as their pictures are there. */
  public async cards(): Promise<string[]> {
    const pictures: Locator = this.hand.getByRole('img');

    return pictures.evaluateAll((images: HTMLImageElement[]) => images.filter((image) => image.naturalWidth > 0).map((image) => image.alt));
  }

  /** The hand, once it has no more than so many cards. */
  public handOf(count: number): Locator {
    return this.hand.filter({ hasNot: this.page.getByRole('button').nth(count) });
  }

  public async playRound(): Promise<void> {
    await this.playUntil(this.result);
  }

  /** Has the table count along from now on, for everybody. */
  public async countAlong(): Promise<void> {
    const aid: Locator = this.page.getByRole('switch', { name: TEXTS.pace.countAlong });
    await this.menu.click();
    await aid.click();
    await this.menu.click();
    await expect(aid).toBeHidden();
  }

  public async chooseDeck(name: string): Promise<void> {
    await this.menu.click();
    await takeDeck(this.page, name);
  }

  /** What the own cards are called, and what is played. */
  public async words(): Promise<string[]> {
    return this.hand
      .getByRole('img')
      .or(this.head.getByRole('img'))
      .evaluateAll((named: Element[]) => named.map((one: Element) => one.getAttribute('alt') ?? one.getAttribute('aria-label') ?? ''));
  }

  /** To the start page; game and seat stay. */
  public async goHome(): Promise<void> {
    await this.menu.click();
    await this.page.getByRole('button', { name: TEXTS.common.toStart }).click();
  }

  /** Gives the seat back, and means it. */
  public async leave(): Promise<void> {
    this.page.once('dialog', (question: Dialog) => void question.accept());
    await this.menu.click();
    await this.page.getByRole('button', { name: new RegExp(`^(${TEXTS.table.leave}|${TEXTS.table.end})$`) }).click();
  }

  /** What stands in the middle of the table for a moment. It is there a second time, for whoever only hears it. */
  public announced(text: string): Locator {
    return this.page.getByText(text).first();
  }

  /** Does what is possible, the wish first, otherwise as little as possible, until `goal` is there. */
  public async playUntil(goal: Locator, wish: Wish = null): Promise<void> {
    while (!(await goal.isVisible())) {
      await goal.or(this.clearTrick).or(this.leaveIt).or(this.bid).or(this.sidi).or(this.playable).or(this.nextRound).first().waitFor();

      // Somebody else may have been faster than this hand: then look again. Whoever plays for the result must not go on from it.
      await this.act(wish, goal !== this.result).catch(() => undefined);
    }
  }

  /** Opens the last trick and gives back what one sees then. */
  public async lookAtLastTrick(): Promise<Locator> {
    await this.lastTrick.click();

    return this.page.locator('[popover]').filter({ hasText: TEXTS.table.lastTrick });
  }

  private async act(wish: Wish, goesOn: boolean): Promise<void> {
    if (await this.clearTrick.isVisible()) {
      await this.touch(this.clearTrick);
    } else if (wish === 'bid' && (await this.bid.isVisible())) {
      await this.touch(this.bid);
    } else if (wish === 'sidi' && (await this.sidi.isVisible())) {
      await this.touch(this.sidi);
    } else if (await this.leaveIt.isVisible()) {
      await this.touch(this.leaveIt);
    } else if (goesOn && (await this.nextRound.isVisible())) {
      await this.touch(this.nextRound);
    } else if (await this.playable.first().isVisible()) {
      const cards: number = await this.hand.getByRole('button').count();
      await this.touch(this.playable.first());

      if (this.isTouch) {
        await expect(this.tapAgain).toBeVisible({ timeout: NEXT_LOOK_MS });
        await this.touch(this.playable.first());
      }

      // It only leaves the hand with the next screen, and whoever counts the cards then must not count it too.
      await expect(this.hand.getByRole('button')).toHaveCount(cards - 1, { timeout: NEXT_LOOK_MS });
    }
  }

  private async touch(what: Locator): Promise<void> {
    await what.click({ timeout: NEXT_LOOK_MS });
  }
}
