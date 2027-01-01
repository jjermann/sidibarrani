import { expect, Locator, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { TablePage } from './table.page';

/** The button that begins: `Spielen`, `Mit 2 KI starten` or `Bereit`. */
const BEGIN: RegExp = new RegExp(`^(${TEXTS.setup.play}|${TEXTS.setup.startWithAi.replace('{count}', '\\d')}|${TEXTS.setup.ready})$`);

/** The table before a game: who sits where, and by which rules. */
export class SetupPage {
  private constructor(private readonly page: Page) {}

  public static async of(page: Page): Promise<SetupPage> {
    await expect(page.getByRole('article').first()).toBeVisible();

    return new SetupPage(page);
  }

  public get link(): string {
    return this.page.url();
  }

  public get code(): string {
    return this.link.split('/').at(-1) ?? '';
  }

  public seatOf(name: string): Locator {
    return this.page.getByRole('article').filter({ hasText: name });
  }

  /** The first free seat; next to whoever opened the table, so an opponent. In a running game an AI plays the round to its end. */
  public async sit(name: string): Promise<void> {
    await this.page.getByLabel(TEXTS.name.label).fill(name);
    await this.page.getByRole('button', { name: TEXTS.setup.sitHere }).first().click();
    await expect(this.page.getByRole('heading', { name: TEXTS.setup.friends })).toBeVisible();
  }

  /** The shortest game there is, against AIs that make it easy. */
  public async chooseShortGame(): Promise<void> {
    await this.page.getByRole('combobox', { name: TEXTS.setup.level }).selectOption(TEXTS.levels.Beginner);
    await this.page.getByText(TEXTS.rules.adjust).click();
    await this.page.getByRole('combobox', { name: TEXTS.rules.names.target }).selectOption('500');
    // Whoever begins before the new rules are back on the page agrees to the old ones, and is refused.
    await expect(this.page.getByRole('button', { name: TEXTS.rules.presets.Custom, pressed: true })).toBeVisible();
  }

  /** Lets everybody who opens the app find the table. */
  public async showOnStartPage(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.setup.invite }).click();
    await this.page.getByRole('switch', { name: TEXTS.setup.listed }).click();
    await this.page.getByRole('button', { name: TEXTS.common.close }).click();
  }

  /** Wants to begin. Once everybody does, the cards are dealt. */
  public async begin(): Promise<void> {
    await this.page.getByRole('button', { name: BEGIN }).click();
  }

  public async start(): Promise<TablePage> {
    return TablePage.of(this.page);
  }
}
