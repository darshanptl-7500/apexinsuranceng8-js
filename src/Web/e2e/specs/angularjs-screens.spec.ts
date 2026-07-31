import { test, expect } from '../helpers/auth.fixture';
import { APP_SCREENS } from '../fixtures/screens';
import { expectScreenLoaded, gotoHash } from '../helpers/navigation';

const AJ = APP_SCREENS.filter((s) => s.kind === 'angularjs' && !s.requiresId);

test.describe('AngularJS module screens', () => {
  for (const screen of AJ) {
    test(`${screen.state}: ${screen.title}`, async ({ authenticatedPage: page }) => {
      await gotoHash(page, screen.path);
      await expectScreenLoaded(page, screen.marker, screen.title);
      await expect(page.locator('[ui-view], .page-header, h1, form, table, .acip-page-content').first()).toBeVisible();
    });
  }
});

test.describe('Layout chrome (authenticated)', () => {
  test('main shell has navigation chrome', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/dashboard/executive');
    await expect(page.locator('.acip-sidebar, .acip-main-layout').first()).toBeVisible({ timeout: 15_000 });
  });
});
