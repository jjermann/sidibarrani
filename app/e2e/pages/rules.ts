import { expect, Page } from '@playwright/test';
import { TEXTS } from '../../src/app/texts/texts';

/** Changes one rule, at a table or among the settings. Whoever began before it counts would agree to the old rules, and be refused. */
export async function chooseRule(page: Page, key: 'target' | 'doubling', value: string): Promise<void> {
  await page.getByRole('button', { name: TEXTS.rules.adjust }).click();
  await page.getByRole('combobox', { name: TEXTS.rules.names[key] }).selectOption(value);
  await page.getByRole('button', { name: TEXTS.common.back }).click();
  await expect(page.getByRole('button', { name: TEXTS.rules.presets.Custom, pressed: true })).toBeVisible();
}
