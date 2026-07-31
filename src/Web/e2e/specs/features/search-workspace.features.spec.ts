import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';

test.describe('Feature: Search & Workspace', () => {
  test('global search accepts a query', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/search/?q=policy');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, form, input').first()).toBeVisible();

    const input = page.locator('input[type="search"], input[ng-model*="q"], input[placeholder*="Search"]').first();
    if (await input.isVisible().catch(() => false)) {
      await input.fill('customer');
      await input.press('Enter');
      await waitForPageIdle(page);
    }
  });

  test('saved searches screen loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/search/saved');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table, .list-group').first()).toBeVisible();
  });

  test('workspace home loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/workspace');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, .panel, .acip-workspace').first()).toBeVisible();
  });

  test('header global search is present in shell', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/dashboard/executive');
    await waitForPageIdle(page);
    await expect(
      page.getByPlaceholder(/Search policies, claims, customers/i).first()
    ).toBeVisible();
  });
});
