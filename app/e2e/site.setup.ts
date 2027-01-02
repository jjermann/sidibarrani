import { expect, test } from '@playwright/test';

test('should answer before anybody plays', async ({ request }) => {
  await expect(async () => {
    await expect(await request.get('./health')).toBeOK();
  }).toPass({ timeout: 60_000 });
});
