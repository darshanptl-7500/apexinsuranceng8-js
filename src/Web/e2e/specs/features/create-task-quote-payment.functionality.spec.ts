import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import {
  clickCreateSubmit,
  expectCreateSucceeded,
  expectValidationFeedback,
  fillLabeled,
  fieldByLabel,
  pickTypeaheadFirst,
  selectFirstProduct,
} from '../../helpers/forms';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Functionality: Task, quote, payment + validations', () => {
  test('task create validates required name', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/workflow/tasks/new');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Task/i }).first()).toBeVisible();

    const name = fieldByLabel(page, /Task name/i);
    if (await name.isVisible().catch(() => false)) {
      await name.fill('');
    }
    await clickCreateSubmit(page);
    await expectValidationFeedback(page);
  });

  test('creates a workflow task', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/workflow/tasks/new');
    await waitForPageIdle(page);

    const stamp = Date.now();
    await fillLabeled(page, /Task name/i, `E2E Task ${stamp}`);
    const priority = fieldByLabel(page, /Priority/i);
    if (await priority.isVisible().catch(() => false)) {
      await priority.selectOption({ label: 'Normal' }).catch(async () => priority.selectOption('Normal'));
    }
    await fillLabeled(page, /Notes/i, 'Created by Playwright e2e');

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Task .+ created|created|success/i);
  });

  test('quote create validates required fields', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/dashboard/new-quote');
    await waitForPageIdle(page);
    await expectAnyVisible(page, [
      (p) => p.getByRole('heading', { name: /New Quote/i }),
      (p) => p.locator('.acip-quote-create'),
      (p) => p.getByText(/Create New Quote/i),
      (p) => p.locator('form'),
    ]);
    const submit = page.getByRole('button', { name: /Create New Quote/i }).first();
    if (await submit.isVisible().catch(() => false)) {
      await submit.click();
      await expectValidationFeedback(page);
    }
  });

  test('creates a quote when customer + product available', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/dashboard/new-quote');
    await waitForPageIdle(page);

    const customerOk = await pickTypeaheadFirst(
      page,
      /Search by customer name or number|Search/i,
      'a'
    );
    test.skip(!customerOk, 'No customers for quote typeahead');

    const productOk = await selectFirstProduct(page);
    test.skip(!productOk, 'No products for quote create');

    await fillLabeled(page, /Quoted premium|Premium/i, '9999');
    const effective = fieldByLabel(page, /Effective/i);
    if (await effective.isVisible().catch(() => false)) {
      await effective.fill(new Date().toISOString().slice(0, 10));
    }

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Quote .+ created|created|success/i);
  });

  test('record payment panel validates required invoice/amount', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/billing/payments');
    await waitForPageIdle(page);

    const record = page.getByRole('button', { name: /Record payment/i }).first();
    if (await record.isVisible().catch(() => false)) {
      await record.click();
      await waitForPageIdle(page);
    }

    const save = page.getByRole('button', { name: /Save payment/i }).first();
    test.skip(!(await save.isVisible().catch(() => false)), 'Record payment UI not available');
    // Form stays invalid until invoice + amount are filled — submit stays disabled
    await expect(save).toBeDisabled();
  });
});
