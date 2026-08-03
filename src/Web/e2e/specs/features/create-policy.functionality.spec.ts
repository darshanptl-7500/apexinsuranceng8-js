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

async function fillPolicyDates(page: import('@playwright/test').Page): Promise<void> {
  const effective = fieldByLabel(page, /Effective/i);
  const expiration = fieldByLabel(page, /Expiration/i);
  const today = new Date();
  const inYear = new Date(today);
  inYear.setFullYear(today.getFullYear() + 1);
  const toInput = (d: Date) => d.toISOString().slice(0, 10);
  if (await effective.isVisible().catch(() => false)) {
    await effective.fill(toInput(today));
  }
  if (await expiration.isVisible().catch(() => false)) {
    await expiration.fill(toInput(inYear));
  }
}

test.describe('Functionality: Create policy + validations', () => {
  test('empty policy submit shows validation', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/policies/new');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Policy/i }).first()).toBeVisible();
    await clickCreateSubmit(page);
    await expectValidationFeedback(page);
  });

  test('creates a policy when customer + product lookups work', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/policies/new');
    await waitForPageIdle(page);

    const customerOk = await pickTypeaheadFirst(
      page,
      /Search by customer name or number/i,
      'a'
    );
    test.skip(!customerOk, 'No customers available from API typeahead');

    const productOk = await selectFirstProduct(page);
    test.skip(!productOk, 'No products loaded for policy create');

    await fillPolicyDates(page);
    await fillLabeled(page, /Written premium/i, '12500');

    const status = fieldByLabel(page, /^Status$/i);
    if (await status.isVisible().catch(() => false)) {
      await status.selectOption({ label: 'Active' }).catch(async () => status.selectOption('Active'));
    }

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Policy .+ created|created/i);
  });

  test('cancel returns to policies list', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/policies/new');
    await waitForPageIdle(page);
    await page.getByRole('button', { name: /Cancel|Back to policies/i }).first().click();
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Policies/i }).first()).toBeVisible();
  });
});
