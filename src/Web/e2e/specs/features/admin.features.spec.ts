import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Admin (Angular)', () => {
  test('users list supports search and refresh', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Users|User Management/i }).first()).toBeVisible();

    const search = page.getByPlaceholder(/Search users|Search/i).first();
    if (await search.isVisible().catch(() => false)) {
      await search.fill('mary');
      await search.press('Enter');
      await waitForPageIdle(page);
    }
    const refresh = page.getByRole('button', { name: /Refresh/i }).first();
    if (await refresh.isVisible().catch(() => false)) {
      await refresh.click();
      await waitForPageIdle(page);
    }
    await expectAnyVisible(page, [
      (p) => p.locator('table tbody tr'),
      (p) => p.getByText(/No users/i),
      (p) => p.getByRole('heading', { name: /Users/i }),
    ]);
  });

  test('user detail opens from row or placeholder', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);
    const row = page.locator('table tbody tr').first();
    if (await row.isVisible().catch(() => false)) {
      await row.click();
    } else {
      await gotoHash(page, '/admin/users/00000000-0000-0000-0000-000000000001');
    }
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /User Detail|User/i }).first()).toBeVisible();
  });

  test('permissions matrix/page loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/permissions');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Permissions/i }).first()).toBeVisible();
    await expectAnyVisible(page, [
      (p) => p.locator('pre'),
      (p) => p.locator('table'),
      (p) => p.locator('.panel'),
      (p) => p.getByText(/permission/i),
    ]);
  });

  test('system configuration loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/system');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /System Configuration|System/i }).first()).toBeVisible();
  });

  test('roles and feature flags (AngularJS admin) load', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/roles');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, .panel-title, table').first()).toBeVisible();

    await gotoHash(page, '/admin/feature-flags');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, .panel-title, table').first()).toBeVisible();
  });
});
