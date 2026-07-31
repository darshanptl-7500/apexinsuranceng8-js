import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Brokers (Angular)', () => {
  test('list loads broker directory with search', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/brokers/');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Brokers/i }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: /Refresh/i }).first()).toBeVisible();

    const search = page.getByPlaceholder(/Search brokers|Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('Broker');
      await page.getByRole('button', { name: /^Search$/i }).first().click();
      await waitForPageIdle(page);
    }

    await expectAnyVisible(page, [
      (p) => p.locator('table tbody tr'),
      (p) => p.getByText(/No brokers/i),
      (p) => p.getByText(/Broker Directory/i),
    ]);
  });

  test('broker detail mounts for first row or placeholder id', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/brokers/');
    await waitForPageIdle(page);
    const row = page.locator('table tbody tr').first();
    if (await row.isVisible().catch(() => false)) {
      await row.click();
    } else {
      await gotoHash(page, '/brokers/00000000-0000-0000-0000-000000000001');
    }
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Broker/i }).first()).toBeVisible();
  });
});
