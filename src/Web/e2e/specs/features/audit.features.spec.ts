import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Audit (Angular)', () => {
  test('audit log supports search and refresh', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/audit/log');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Audit Log/i }).first()).toBeVisible();

    const search = page.getByPlaceholder(/Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('login');
      await page.getByRole('button', { name: /Go|Search/i }).first().click();
      await waitForPageIdle(page);
    }
    await page.getByRole('button', { name: /Refresh/i }).first().click();
    await waitForPageIdle(page);
    await expectAnyVisible(page, [
      (p) => p.locator('table'),
      (p) => p.getByText(/No records/i),
    ]);
  });

  test('login history loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/audit/login-history');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Login History/i }).first()).toBeVisible();
  });

  test('compliance reports loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/audit/compliance');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Compliance/i }).first()).toBeVisible();
  });
});
