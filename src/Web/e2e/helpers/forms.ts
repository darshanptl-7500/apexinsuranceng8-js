import { expect, type Locator, type Page } from '@playwright/test';
import { waitForPageIdle } from './navigation';

/** Form-group input next to a label containing text. */
export function fieldByLabel(page: Page, label: string | RegExp): Locator {
  return page.locator('.form-group').filter({ hasText: label }).locator('input, textarea, select').first();
}

export async function fillLabeled(
  page: Page,
  label: string | RegExp,
  value: string
): Promise<boolean> {
  const field = fieldByLabel(page, label);
  if (!(await field.isVisible().catch(() => false))) return false;
  const tag = await field.evaluate((el) => el.tagName.toLowerCase());
  if (tag === 'select') {
    await field.selectOption({ label: value }).catch(async () => {
      await field.selectOption({ value });
    });
  } else {
    await field.fill(value);
  }
  return true;
}

/**
 * Typeahead: type query, click search (or wait for results), pick first result.
 * Returns false if no results (tests can soft-skip create that depends on lookups).
 */
export async function pickTypeaheadFirst(
  page: Page,
  placeholder: string | RegExp,
  query = 'a'
): Promise<boolean> {
  const input = page.getByPlaceholder(placeholder).first();
  if (!(await input.isVisible().catch(() => false))) return false;
  if (await input.isDisabled().catch(() => false)) {
    // Already selected
    return true;
  }

  await input.fill(query);
  // Trigger search via adjacent search button when present
  const group = input.locator('xpath=ancestor::div[contains(@class,"input-group")][1]');
  const searchBtn = group.locator('button').filter({ has: page.locator('.glyphicon-search') }).first();
  if (await searchBtn.isVisible().catch(() => false)) {
    await searchBtn.click();
  } else {
    await input.press('Enter').catch(() => null);
  }

  const results = page.locator('.list-group-item').filter({ hasNotText: /Selected/i });
  try {
    await results.first().waitFor({ state: 'visible', timeout: 12_000 });
  } catch {
    return false;
  }
  await results.first().click();
  await page.waitForTimeout(300);
  return true;
}

/** Submit primary create button by common labels. */
export async function clickCreateSubmit(page: Page): Promise<void> {
  const btn = page
    .getByRole('button', {
      name: /Create New Customer|Create customer|Create claim|Create New Policy|Create New Submission|Create task|Create New Quote|Create user|Save payment|Register document|Create$/i,
    })
    .first();
  await expect(btn).toBeVisible({ timeout: 10_000 });
  await btn.click();
  await waitForPageIdle(page);
}

/** After empty submit, expect validation error banner or still on create page. */
export async function expectValidationFeedback(page: Page): Promise<void> {
  await page.waitForTimeout(400);
  const hasError = await page.locator('.alert-danger, .help-block.text-danger, .has-error').first().isVisible().catch(() => false);
  const stillOnCreate = await page
    .getByRole('heading', { name: /New |Create |Upload |Add /i })
    .first()
    .isVisible()
    .catch(() => false);
  expect(hasError || stillOnCreate, 'Expected validation error or to remain on create form').toBeTruthy();
}

/** Success toast/alert or navigated away from create heading. */
export async function expectCreateSucceeded(page: Page, successText?: RegExp): Promise<void> {
  const deadline = Date.now() + 20_000;
  while (Date.now() < deadline) {
    if (successText && (await page.getByText(successText).first().isVisible().catch(() => false))) {
      return;
    }
    if (await page.locator('.alert-success').first().isVisible().catch(() => false)) {
      return;
    }
    // Navigated to detail/workbench/list
    if (await page.locator('.acip-workbench, .nav-tabs').first().isVisible().catch(() => false)) {
      return;
    }
    const createHeading = page.getByRole('heading', { name: /^New /i }).first();
    if (!(await createHeading.isVisible().catch(() => false))) {
      return;
    }
    await page.waitForTimeout(300);
  }
  expect(
    false,
    'Expected create success alert, workbench, or navigation away from create form'
  ).toBeTruthy();
}

export async function selectFirstProduct(page: Page): Promise<boolean> {
  const product = page.locator('.form-group').filter({ hasText: /^Product/ }).locator('select').first();
  if (!(await product.isVisible().catch(() => false))) return false;
  await product.waitFor({ state: 'visible', timeout: 15_000 });
  // Wait for options beyond placeholder
  const deadline = Date.now() + 15_000;
  while (Date.now() < deadline) {
    const count = await product.locator('option').count();
    if (count > 1) break;
    await page.waitForTimeout(300);
  }
  const options = product.locator('option');
  const n = await options.count();
  if (n <= 1) return false;
  const value = await options.nth(1).getAttribute('value');
  if (!value) return false;
  await product.selectOption(value);
  return true;
}
