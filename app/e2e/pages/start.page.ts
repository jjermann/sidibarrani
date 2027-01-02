import { expect, Locator, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { takeDeck } from './deck-sheet';
import { SetupPage } from './setup.page';
import { TablePage } from './table.page';

/** Where everybody begins: the two ways into a game. */
export class StartPage {
  public readonly alone: Locator;
  /** The ways back to a game that goes on. */
  public readonly aloneAgain: Locator;
  public readonly friendsAgain: Locator;

  public constructor(private readonly page: Page) {
    this.alone = page.getByRole('button', { name: TEXTS.start.alone });
    this.aloneAgain = page.getByRole('button', { name: TEXTS.start.aloneAgain });
    this.friendsAgain = page.getByRole('button', { name: TEXTS.start.friendsAgain });
  }

  public async open(): Promise<void> {
    await this.page.goto('./');
  }

  public async openSettings(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.settings.title }).click();
  }

  public async chooseDeck(name: string): Promise<void> {
    await this.openSettings();
    await takeDeck(this.page, name);
    await this.comeBack();
  }

  /** From now on the shortest game there is, against AIs that make it easy. */
  public async chooseShortGame(): Promise<void> {
    await this.openSettings();
    await this.page.getByRole('combobox', { name: TEXTS.setup.level }).selectOption(TEXTS.levels.Beginner);
    await this.page.getByRole('button', { name: TEXTS.rules.adjust }).click();
    await this.page.getByRole('combobox', { name: TEXTS.rules.names.target }).selectOption('500');
    await this.page.getByRole('button', { name: TEXTS.common.back }).click();
    // Whoever goes before it counts begins by the old rules.
    await expect(this.page.getByRole('button', { name: TEXTS.rules.presets.Custom, pressed: true })).toBeVisible();
    await this.comeBack();
  }

  /** Straight into the cards. */
  public async playAlone(): Promise<TablePage> {
    await this.alone.click();

    return TablePage.of(this.page);
  }

  /** A table for friends. Somebody who comes for the first time is asked for the name. */
  public async openTable(name: string): Promise<SetupPage> {
    await this.page.getByRole('button', { name: TEXTS.start.friends }).click();
    await this.page.getByLabel(TEXTS.name.label).fill(name);
    await this.page.getByRole('button', { name: TEXTS.start.openTable, exact: true }).click();

    return SetupPage.of(this.page);
  }

  /** As if somebody had sent the link. */
  public async follow(link: string): Promise<SetupPage> {
    await this.page.goto(link);

    return SetupPage.of(this.page);
  }

  /** As if somebody had read the code out. */
  public async enterCode(code: string): Promise<SetupPage> {
    await this.page.getByRole('button', { name: TEXTS.start.enterCode }).click();
    await this.page.getByLabel(TEXTS.start.code).fill(code);

    return SetupPage.of(this.page);
  }

  /** A table in the list, by the name of somebody who sits there. */
  public openTableOf(name: string): Locator {
    return this.page.getByRole('button', { name });
  }

  private async comeBack(): Promise<void> {
    await this.page.getByRole('button', { name: TEXTS.common.toStart }).click();
  }
}
