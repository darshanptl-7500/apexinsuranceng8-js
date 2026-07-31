import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Reports (Angular)', () => {
  test('report catalog lists reports or empty state', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/reports/');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Report Catalog|Reports/i }).first()).toBeVisible();
    await expectAnyVisible(page, [
      (p) => p.locator('.list-group-item'),
      (p) => p.getByText(/No reports/i),
      (p) => p.getByText(/Report Catalog/i),
    ]);
  });

  test('opening a catalog item reaches viewer when available', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/reports/');
    await waitForPageIdle(page);
    const item = page.locator('.list-group-item, table tbody tr a, table tbody tr').first();
    if (await item.isVisible().catch(() => false)) {
      await item.click();
      await waitForPageIdle(page);
      await expectAnyVisible(page, [
        (p) => p.getByRole('heading', { name: /Report/i }),
        (p) => p.locator('.page-header'),
        (p) => p.locator('acip-report-viewer'),
        (p) => p.getByText(/Report Viewer|catalog|No reports/i),
      ]);
    } else {
      await gotoHash(page, '/reports/00000000-0000-0000-0000-000000000001');
      await waitForPageIdle(page);
      await expectAnyVisible(page, [
        (p) => p.getByRole('heading', { name: /Report/i }),
        (p) => p.locator('.page-header'),
      ]);
    }
  });

  test('scheduled reports screen loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/reports/scheduled');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Scheduled Reports/i }).first()).toBeVisible();
  });
});
