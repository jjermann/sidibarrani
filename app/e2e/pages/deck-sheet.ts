import { Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';

/** Takes another deck. Whoever calls this has opened the settings, or the menu. */
export async function takeDeck(page: Page, name: string): Promise<void> {
  await page.getByRole('button', { name: TEXTS.settings.deck }).click();
  await page.getByRole('button', { name }).click();
  await page.getByRole('button', { name: TEXTS.common.close }).click();
}
