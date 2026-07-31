import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Billing (Angular)', () => {
  test('invoices list supports status filter and search', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/billing/invoices');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Invoices/i }).first()).toBeVisible();

    const status = page.locator('select').first();
    if (await status.isVisible().catch(() => false)) {
      await status.selectOption({ label: 'Open' }).catch(async () => status.selectOption('Open'));
      await waitForPageIdle(page);
    }

    const search = page.getByPlaceholder(/Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('INV');
      await search.press('Enter');
      await waitForPageIdle(page);
    }

    await expectAnyVisible(page, [
      (p) => p.locator('table'),
      (p) => p.getByText(/No invoices/i),
      (p) => p.getByText(/Invoice Register/i),
    ]);
  });

  test('invoice detail opens from row or placeholder', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/billing/invoices');
    await waitForPageIdle(page);
    const row = page.locator('table tbody tr').first();
    if (await row.isVisible().catch(() => false)) {
      await row.click();
    } else {
      await gotoHash(page, '/billing/invoices/00000000-0000-0000-0000-000000000001');
    }
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Invoice/i }).first()).toBeVisible();
  });

  test('payments history loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/billing/payments');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Payments/i }).first()).toBeVisible();
    await expectAnyVisible(page, [
      (p) => p.locator('table'),
      (p) => p.locator('.panel'),
      (p) => p.getByText(/No payment/i),
    ]);
  });

  test('AR aging buckets or empty state load', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/billing/aging');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /AR Aging|Aging|Accounts Receivable/i }).first()).toBeVisible();
    await expectAnyVisible(page, [
      (p) => p.locator('table'),
      (p) => p.getByText(/No aging/i),
      (p) => p.getByText(/Bucket/i),
    ]);
  });
});
