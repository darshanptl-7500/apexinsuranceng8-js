import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Notifications (Angular)', () => {
  test('notification center loads list or empty state', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/notifications/');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Notification/i }).first()).toBeVisible();
    await expectAnyVisible(page, [
      (p) => p.locator('.list-group-item'),
      (p) => p.getByText(/No notifications/i),
    ]);
  });

  test('email templates screen loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/notifications/templates');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Email Templates|Templates/i }).first()).toBeVisible();
  });
});
