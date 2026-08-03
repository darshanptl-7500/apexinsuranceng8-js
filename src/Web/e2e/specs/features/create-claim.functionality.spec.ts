import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import {
  clickCreateSubmit,
  expectCreateSucceeded,
  expectValidationFeedback,
  fillLabeled,
  fieldByLabel,
  pickTypeaheadFirst,
} from '../../helpers/forms';

test.describe('Functionality: Create claim / FNOL + validations', () => {
  test('empty claim submit requires policy and description', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/claims/new');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Claim/i }).first()).toBeVisible();

    const desc = fieldByLabel(page, /Loss description/i);
    if (await desc.isVisible().catch(() => false)) {
      await desc.fill('');
    }

    await clickCreateSubmit(page);
    await expectValidationFeedback(page);
  });

  test('FNOL route opens the same claim intake form', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/claims/fnol/new');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /New Claim|First Notice|FNOL/i }).first()).toBeVisible();
    await expect(page.getByText(/Policy/i).first()).toBeVisible();
    await expect(page.getByText(/Loss description|Date of loss/i).first()).toBeVisible();
  });

  test('creates a claim when a policy can be selected', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/claims/new');
    await waitForPageIdle(page);

    const picked = await pickTypeaheadFirst(
      page,
      /Search by policy number or customer/i,
      'POL'
    );
    test.skip(!picked, 'No policies available from API typeahead');

    await fillLabeled(page, /Loss description/i, `E2E FNOL loss description ${Date.now()}`);
    await fillLabeled(page, /Loss location/i, '100 E2E Test Ave');

    const claimType = fieldByLabel(page, /Claim type/i);
    if (await claimType.isVisible().catch(() => false)) {
      await claimType.selectOption({ label: 'Property' }).catch(async () => claimType.selectOption('Property'));
    }

    await clickCreateSubmit(page);
    await expectCreateSucceeded(page, /Claim .+ created|created/i);
  });

  test('cancel returns to claims list', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/claims/new');
    await waitForPageIdle(page);
    await page.getByRole('button', { name: /Cancel|Back to claims/i }).first().click();
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Claims/i }).first()).toBeVisible();
  });
});
