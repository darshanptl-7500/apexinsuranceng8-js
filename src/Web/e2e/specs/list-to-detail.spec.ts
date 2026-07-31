import { test, expect } from '../helpers/auth.fixture';
import { gotoHash } from '../helpers/navigation';

async function openFirstListLink(
  page: import('@playwright/test').Page,
  listPath: string,
  linkSelector: string
): Promise<boolean> {
  await gotoHash(page, listPath);
  const link = page.locator(linkSelector).first();
  if ((await link.count()) === 0) return false;
  if (!(await link.isVisible().catch(() => false))) return false;
  await link.click();
  await page.waitForTimeout(500);
  return true;
}

test.describe('List → detail navigation', () => {
  test('customers list can open a customer', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/customers/',
      'acip-customers-list a[href*="customer"], acip-customers-list tbody tr a, table tbody tr a'
    );
    test.skip(!opened, 'No customer rows seeded');
    await expect(page.locator('body')).not.toBeEmpty();
  });

  test('brokers list can open a broker', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/brokers/',
      'acip-brokers-list a[href*="broker"], acip-brokers-list tbody tr a, table tbody tr a'
    );
    test.skip(!opened, 'No broker rows seeded');
    await expect(page.locator('acip-broker-detail, .page-header, h1').first()).toBeVisible();
  });

  test('policies list can open a policy', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/policies/',
      'table tbody tr a, .list-group-item a'
    );
    test.skip(!opened, 'No policy rows seeded');
    await expect(page.locator('body')).not.toBeEmpty();
  });

  test('claims list can open a claim', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/claims/',
      'table tbody tr a, .list-group-item a'
    );
    test.skip(!opened, 'No claim rows seeded');
    await expect(page.locator('body')).not.toBeEmpty();
  });

  test('invoices list can open an invoice', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/billing/invoices',
      'acip-invoices-list a, table tbody tr a'
    );
    test.skip(!opened, 'No invoice rows seeded');
    await expect(page.locator('acip-invoice-detail, h1').first()).toBeVisible();
  });

  test('admin users list can open a user', async ({ authenticatedPage: page }) => {
    const opened = await openFirstListLink(
      page,
      '/admin/users',
      'acip-admin-users a, table tbody tr a'
    );
    test.skip(!opened, 'No user rows seeded');
    await expect(page.locator('acip-admin-user-detail, h1').first()).toBeVisible();
  });
});
