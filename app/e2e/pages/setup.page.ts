import { expect, Locator, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { TablePage } from './table.page';

/** Who sits where, before a game. */
export class SetupPage {
  private constructor(private readonly page: Page) {}

  public static async of(page: Page): Promise<SetupPage> {
    await expect(page.getByRole('button', { name: TEXTS.setup.share, exact: true })).toBeVisible();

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
