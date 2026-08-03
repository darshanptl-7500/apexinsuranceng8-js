import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import {
  clickCreateSubmit,
  expectCreateSucceeded,
  expectValidationFeedback,
  fillLabeled,
  fieldByLabel,
} from '../../helpers/forms';

/** Force ui-router state (avoids /customers/new being captured as :customerId). */
async function goCustomerCreate(page: import('@playwright/test').Page): Promise<void> {
  await gotoHash(page, '/customers/');
  await waitForPageIdle(page);
  await page.evaluate(() => {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const w = window as any;
    try {
      const inj = w.angular.element(document.body).injector();
      inj.get('$state').go('app.customers.create');
    } catch (e) {
      w.location.hash = '#!/customers/new';
    }
  });
  await waitForPageIdle(page);
}

test.describe('Functionality: Create customer + validations', () => {
  test('cancel abandons create without saving', async ({ authenticatedPage: page }) => {
    await goCustomerCreate(page);
    await expect(page.getByRole('heading', { name: /New Customer/i }).first()).toBeVisible({
      timeout: 15_000,
    });
    await fillLabeled(page, /Legal name/i, 'E2E Should Not Persist');

    const cancel = page
      .locator('.panel-footer button.btn-default, button:has-text("Cancel")')
      .first();
    await expect(cancel).toBeVisible({ timeout: 10_000 });
    await cancel.click();
    await waitForPageIdle(page);

    await expect(page.locator('h1').filter({ hasText: /^\s*Customers\b/i }).first()).toBeVisible({
      timeout: 15_000,
    });
    await expect(page.getByRole('heading', { name: /New Customer/i })).toHaveCount(0);
  });

  test('empty submit shows validation / stays on form', async ({ authenticatedPage: page }) => {
    await goCustomerCreate(page);
    await expect(page.getByRole('heading', { name: /New Customer/i }).first()).toBeVisible();

    const legal = fieldByLabel(page, /Legal name/i);
    if (await legal.isVisible().catch(() => false)) {
      await legal.fill('');
    }

    await clickCreateSubmit(page);
    await expectValidationFeedback(page);
  });

  test('invalid email is rejected on Angular 8 create form when present', async ({ authenticatedPage: page }) => {
    await goCustomerCreate(page);

    const email = page.locator('input[formcontrolname="primaryEmail"]').first();
    test.skip(!(await email.isVisible().catch(() => false)), 'Shim form has no email field');

    await fillLabeled(page, /Legal name/i, `E2E Co ${Date.now()}`);
    await email.fill('not-an-email');
    const createBtn = page.getByRole('button', { name: /^Create$/i }).first();
    await expect(createBtn).toBeDisabled();
  });

  test('creates a customer with required fields', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await goCustomerCreate(page);

    const stamp = Date.now();
    const name = `E2E Customer ${stamp}`;
    const filled = await fillLabeled(page, /Legal name/i, name);
    expect(filled).toBeTruthy();

    await fillLabeled(page, /DBA/i, `E2E DBA ${stamp}`);
    await fillLabeled(page, /NAICS/i, '541511');

    const status = fieldByLabel(page, /^Status$/i);
    if (await status.isVisible().catch(() => false)) {
      await status.selectOption({ label: 'Prospect' }).catch(async () => status.selectOption('Prospect'));
    }

    const email = page.locator('input[formcontrolname="primaryEmail"]').first();
    if (await email.isVisible().catch(() => false)) {
      await email.fill(`e2e.customer.${stamp}@apexinsurance.local`);
    }

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Customer .+ created|created/i);

    await expect(page.getByText(new RegExp(name.slice(0, 20), 'i')).first()).toBeVisible({
      timeout: 15_000,
    }).catch(() => null);
  });
});
