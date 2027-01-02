import { defineConfig, devices, Project } from '@playwright/test';
import { existsSync } from 'node:fs';
import { join } from 'node:path';

/** A finished site to play against, as `check.sh e2e` starts it. Without one Playwright builds and starts this working copy by itself. */
const SITE: string | undefined = process.env['E2E_BASE_URL'];
const BUILT_APP: string = join(__dirname, 'dist/sidibarrani/browser');
/** The offline half takes minutes to build, so `check.sh offline` does that. As long as it is not there, two flows cannot be played. */
const BUILT_OFFLINE: string = join(__dirname, '../artifacts/offline');

// Chromium looks at the certificate once more before it takes a service worker, and `ignoreHTTPSErrors` does not reach that far.
const CHROMIUM: Project['use'] = { launchOptions: { args: ['--ignore-certificate-errors'] } };
const DEVICES: Record<string, Project['use']> = {
  computer: { ...devices['Desktop Chrome'], ...CHROMIUM },
  android: { ...devices['Pixel 7'], ...CHROMIUM },
  iphone: devices['iPhone 15'],
};

/**
 * The same flows on a computer, an Android phone (Chromium) and an iPhone (WebKit). `npm run e2e` is enough; for one flow on one device:
 * `npm run e2e -- --project iphone -g "last trick"`. The offline half by itself: `npm run e2e -- --project "*-offline"`.
 */
export default defineConfig({
  testDir: 'e2e',
  // A busy computer takes several times as long as a free one. Whatever is fast does not wait for these.
  timeout: 180_000,
  expect: { timeout: 20_000 },
  fullyParallel: true,
  // By itself Playwright takes half of the processors. On a large computer those are so many browsers that WebKit no longer gets to draw.
  workers: process.env['CI'] === undefined ? 4 : 2,
  forbidOnly: process.env['CI'] !== undefined,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: SITE ?? process.env['E2E_ADDRESS'],
    // A button that is not there ends a flow sooner than the whole time it has.
    actionTimeout: 60_000,
    // On this computer Caddy signs the certificate itself.
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    // E2E_SCREENSHOTS=1 turns any run into a gallery of all three devices.
    screenshot: process.env['E2E_SCREENSHOTS'] === undefined ? 'only-on-failure' : 'on',
  },
  projects: [
    {
      name: 'site',
      testMatch: 'site.setup.ts',
      ...(SITE === undefined && {
        webServer: {
          command: `npm run --silent build && dotnet run --project ../src/SidiBarrani.Server --no-launch-profile -- --webroot "${BUILT_APP}"`,
          // Port 0 is any that is free, so several checkouts can play at the same time. The server says which one it is.
          env: {
            ASPNETCORE_URLS: 'http://127.0.0.1:0',
            ASPNETCORE_ENVIRONMENT: 'EndToEnd',
            ...(existsSync(BUILT_OFFLINE) && { Offline: BUILT_OFFLINE }),
          },
          wait: { stdout: /Now listening on: (?<e2e_address>http:\S+)/ },
          // If something does not compile, one wants to read what.
          stdout: 'pipe',
          timeout: 300_000,
        },
      }),
    },
    ...Object.entries(DEVICES).flatMap(([name, use]: [string, Project['use']]): Project[] => [
      { name, use, testMatch: 'play.spec.ts', dependencies: ['site'] },
      { name: `${name}-offline`, use, testMatch: 'offline.spec.ts', default: false },
    ]),
  ],
});
