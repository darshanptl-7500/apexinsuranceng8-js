import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';

const DASHBOARDS = [
  { path: '/dashboard/executive', title: /Executive/i },
  { path: '/dashboard/underwriter', title: /Underwriter/i },
  { path: '/dashboard/claims', title: /Claims/i },
  { path: '/dashboard/broker', title: /Broker/i },
  { path: '/dashboard/work-queue', title: /Work Queue|Queue/i },
];

test.describe('Feature: Dashboards', () => {
  for (const dash of DASHBOARDS) {
    test(`loads ${dash.path}`, async ({ authenticatedPage: page }) => {
      await gotoHash(page, dash.path);
      await waitForPageIdle(page);
      await expect(page.getByRole('heading', { name: dash.title }).first()).toBeVisible();
      await expect(page.locator('.acip-stat-card, canvas, table, .page-header, .panel').first()).toBeVisible();
    });
  }

  test('new submission / quote / task create screens open', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/dashboard/new-submission');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();

    await gotoHash(page, '/dashboard/new-quote');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();

    await gotoHash(page, '/dashboard/work-queue/new');
    await waitForPageIdle(page);
    await expect(page.locator('form, h1, .page-header').first()).toBeVisible();
  });
});
