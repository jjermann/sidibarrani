import { defineConfig, devices, LaunchOptions } from '@playwright/test';

// Chromium looks at the certificate once more before it takes a service worker, and `ignoreHTTPSErrors` does not reach that far.
const launchOptions: LaunchOptions = { args: ['--ignore-certificate-errors'] };

// The same flows on a computer, an Android phone (Chromium) and an iPhone (WebKit), against a running server:
// E2E_BASE_URL names it, `check.sh --e2e` starts the site as it runs in operation.
export default defineConfig({
  testDir: 'e2e',
  timeout: 60_000,
  fullyParallel: true,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: process.env['E2E_BASE_URL'] ?? 'http://localhost:4200',
    // On this computer Caddy signs the certificate itself.
    ignoreHTTPSErrors: true,
    trace: 'retain-on-failure',
    // E2E_SCREENSHOTS=1 turns any run into a gallery of all three devices.
    screenshot: process.env['E2E_SCREENSHOTS'] === undefined ? 'only-on-failure' : 'on',
  },
  projects: [
    { name: 'computer', use: { ...devices['Desktop Chrome'], launchOptions } },
    { name: 'android', use: { ...devices['Pixel 7'], launchOptions } },
    { name: 'iphone', use: devices['iPhone 15'] },
  ],
});
