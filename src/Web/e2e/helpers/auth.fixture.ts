import { test as base, type Browser, type Page } from '@playwright/test';
import { prepareAuthenticatedPage } from './navigation';

type AuthFixtures = {
  authenticatedPage: Page;
};

export const test = base.extend<AuthFixtures, { workerPage: Page }>({
  workerPage: [
    async ({ browser }: { browser: Browser }, use) => {
      const page = await browser.newPage();
      await prepareAuthenticatedPage(page);
      await use(page);
      await page.close();
    },
    { scope: 'worker' },
  ],

  authenticatedPage: async ({ workerPage }, use) => {
    await use(workerPage);
  },
});

export { expect } from '@playwright/test';
