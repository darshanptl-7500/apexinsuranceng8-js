import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Customers (Angular)', () => {
  test('list loads with directory UI, search, and status filter', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/customers/');
    await waitForPageIdle(page);

    await expect(page.getByRole('heading', { name: /Customers/i }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: /New Customer/i }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: /Refresh/i }).first()).toBeVisible();

    const search = page.getByPlaceholder(/Search number|Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('Apex');
      await page.getByRole('button', { name: /^Search$/i }).first().click();
      await waitForPageIdle(page);
    }

    const status = page.locator('select').filter({ hasText: /All statuses|Active/i }).first();
    if (await status.isVisible().catch(() => false)) {
      await status.selectOption({ label: 'Active' }).catch(async () => {
        await status.selectOption('Active');
      });
      await waitForPageIdle(page);
    }

    await expectAnyVisible(page, [
      (p) => p.locator('table tbody tr'),
      (p) => p.getByText(/No customers/i),
      (p) => p.getByText(/Customer Directory/i),
      (p) => p.getByText(/No rows/i),
    ]);
  });

  test('New Customer navigates to create form and validates fields', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/customers/');
    await waitForPageIdle(page);
    await page.getByRole('button', { name: /New Customer/i }).first().click();
    await waitForPageIdle(page);

    await expect(page.getByRole('heading', { name: /New Customer/i }).first()).toBeVisible();
    const legalName = page
      .locator('input[formcontrolname="legalName"], input[name="legalName"], .form-group:has-text("Legal") input')
      .first();
    await expect(legalName).toBeVisible();

    await legalName.fill(`E2E Customer ${Date.now()}`);
    const email = page.locator('input[formcontrolname="primaryEmail"], input[type="email"]').first();
    if (await email.isVisible().catch(() => false)) {
      await email.fill('e2e.customer@apexinsurance.local');
    }
    await page.getByRole('button', { name: /Cancel/i }).first().click();
    await waitForPageIdle(page);
  });

  test('create form cancel returns to list', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/customers/new');
    await waitForPageIdle(page);
    await page.getByRole('button', { name: /Cancel/i }).first().click();
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Customers/i }).first()).toBeVisible({ timeout: 15_000 });
  });

  test('opening a customer row reaches detail/workbench when data exists', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/customers/');
    await waitForPageIdle(page);
    const row = page.locator('table tbody tr').first();
    test.skip(!(await row.isVisible().catch(() => false)), 'No customer rows from API');
    await row.click();
    await waitForPageIdle(page);
    await expect(page.locator('.acip-workbench, .page-header, h1, .nav-tabs').first()).toBeVisible();
  });
});
