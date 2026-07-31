import { expect, type Locator, type Page } from '@playwright/test';

/** Assert at least one of the locators is visible. */
export async function expectAnyVisible(
  page: Page,
  builders: Array<(p: Page) => Locator>,
  message?: string
): Promise<void> {
  const deadline = Date.now() + 12_000;
  while (Date.now() < deadline) {
    for (const build of builders) {
      if (await build(page).first().isVisible().catch(() => false)) {
        return;
      }
    }
    await page.waitForTimeout(200);
  }
  expect(false, message || 'Expected one of several locators to be visible').toBeTruthy();
}
