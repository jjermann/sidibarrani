import { expect, Locator, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { TablePage } from './table.page';

/** Who sits where, before a game. */
export class SetupPage {
  private constructor(private readonly page: Page) {}

  public static async of(page: Page): Promise<SetupPage> {
    await expect(page.getByRole('article').first()).toBeVisible();

    return new SetupPage(page);
  }

  public get link(): string {
    return this.page.url();
  }

  public seatOf(name: string): Locator {
    return this.page.getByRole('article').filter({ hasText: name });
  }

  /** The first free seat; next to whoever opened the table, so an opponent. */
  public async sit(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.setup.sitHere }).first().click();
  }

  /** Joins a running game in the place of an AI, which plays the present round to its end. */
  public async takeOver(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.setup.takeOver }).first().click();
    await expect(this.page.getByRole('status').filter({ hasText: TEXTS.setup.fromNextRound })).toBeVisible();
  }

  public async fillWithAi(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.setup.fillWithAi }).click();
  }

  public async getReady(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.setup.ready, exact: true }).click();
  }

  /** Once everybody is ready, the cards are dealt. */
  public async start(): Promise<TablePage> {
    return TablePage.of(this.page);
  }
}
