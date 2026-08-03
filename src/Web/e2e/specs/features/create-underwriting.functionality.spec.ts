import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import {
  clickCreateSubmit,
  expectCreateSucceeded,
  expectValidationFeedback,
  fillLabeled,
  pickTypeaheadFirst,
  selectFirstProduct,
} from '../../helpers/forms';

test.describe('Functionality: Underwriting submission + validations', () => {
  test('empty submission shows validation', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/underwriting/new');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Submission/i }).first()).toBeVisible();
    await clickCreateSubmit(page);
    await expectValidationFeedback(page);
  });

  test('dashboard new-submission opens the same intake form', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/dashboard/new-submission');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Submission/i }).first()).toBeVisible();
    await expect(page.getByText(/Customer/i).first()).toBeVisible();
    await expect(page.getByText(/Product/i).first()).toBeVisible();
  });

  test('creates an underwriting submission when lookups work', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/underwriting/new');
    await waitForPageIdle(page);

    const customerOk = await pickTypeaheadFirst(
      page,
      /Search by customer name or number/i,
      'a'
    );
    test.skip(!customerOk, 'No customers available from API typeahead');

    const productOk = await selectFirstProduct(page);
    test.skip(!productOk, 'No products loaded for submission create');

    await fillLabeled(page, /Est\.? premium|Estimated premium/i, '50000');
    await fillLabeled(page, /State/i, 'CA');
    await fillLabeled(page, /Notes|Risk location/i, `E2E UW submission ${Date.now()}`);

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Submission .+ created|created|success/i);
  });

  test('underwriting queue lists submissions after create path', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/underwriting/queue');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Underwriting|Queue|Submission/i }).first()).toBeVisible();
    await expect(page.locator('table, .list-group, .panel').first()).toBeVisible();
  });
});
