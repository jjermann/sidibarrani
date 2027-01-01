import { Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';
import { SetupPage } from './setup.page';
import { TablePage } from './table.page';

export class LobbyPage {
  public constructor(private readonly page: Page) {}

  public async open(name: string): Promise<void> {
    await this.page.goto('/');
    await this.page.getByLabel(TEXTS.lobby.name).fill(name);
  }

  public async playAlone(): Promise<TablePage> {
    await this.page.getByRole('button', { name: TEXTS.lobby.alone }).click();

    return TablePage.of(this.page);
  }

  public async openRoom(): Promise<SetupPage> {
    await this.page.getByRole('button', { name: TEXTS.lobby.friends }).click();

    return SetupPage.of(this.page);
  }

  /** Opens the app again and goes back to the table where the own seat still waits. */
  public async goOn(): Promise<void> {
    await this.page.goto('/');
    await this.page.getByRole('button', { name: TEXTS.lobby.goOn }).click();
  }

  /** As if somebody had sent the link. */
  public async follow(link: string): Promise<SetupPage> {
    await this.page.goto(link);

    return SetupPage.of(this.page);
  }
}
