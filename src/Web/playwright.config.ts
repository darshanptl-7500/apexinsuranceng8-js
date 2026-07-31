import { defineConfig, devices } from '@playwright/test';

const chromeChannel =
  process.env.ACIP_E2E_CHANNEL === 'chrome'
    ? ({ channel: 'chrome' as const })
    : {};

/** Capture screenshots on pass and fail by default. Override with ACIP_E2E_SCREENSHOT=only-on-failure|off */
const screenshotMode =
  (process.env.ACIP_E2E_SCREENSHOT as 'on' | 'off' | 'only-on-failure' | undefined) || 'on';

/**
 * ACIP SPA e2e — hash routing on port 9000.
 * Requires API at http://localhost:8080.
 */
export default defineConfig({
  testDir: './e2e/specs',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  workers: 1,
  timeout: 60_000,
  expect: { timeout: 15_000 },
  reporter: [
    ['list'],
    ['html', { open: 'never', outputFolder: 'playwright-report' }],
  ],
  use: {
    baseURL: process.env.ACIP_BASE_URL || 'http://localhost:9000',
    trace: 'off',
    screenshot: screenshotMode,
    video: 'off',
    actionTimeout: 10_000,
    navigationTimeout: 20_000,
    ...chromeChannel,
    ...devices['Desktop Chrome'],
  },
  projects: [
    {
      name: 'chromium',
      use: {
        ...devices['Desktop Chrome'],
        ...chromeChannel,
      },
    },
  ],
  webServer: process.env.ACIP_SKIP_WEBSERVER
    ? undefined
    : {
        command: 'npm start',
        url: 'http://localhost:9000',
        reuseExistingServer: !process.env.CI,
        timeout: 180_000,
      },
});
