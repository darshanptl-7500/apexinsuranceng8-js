import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';

test.describe('Feature: Policies / Underwriting / Claims / Workflow', () => {
  test('policies list and create', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/policies/');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();

    await gotoHash(page, '/policies/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();

    await gotoHash(page, '/policies/compare');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, form').first()).toBeVisible();
  });

  test('underwriting queue and create submission', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/underwriting/queue');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();

    await gotoHash(page, '/underwriting/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();
  });

  test('claims list, create, and FNOL', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/claims/');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();

    await gotoHash(page, '/claims/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();

    await gotoHash(page, '/claims/fnol/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();
  });

  test('workflow tasks, SLA, and designer', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/workflow/tasks');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();

    await gotoHash(page, '/workflow/tasks/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();

    await gotoHash(page, '/workflow/sla');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();

    await gotoHash(page, '/workflow/designer');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, table').first()).toBeVisible();
  });
});
