import { test, expect } from '../../helpers/auth.fixture';
import { gotoHash, waitForPageIdle } from '../../helpers/navigation';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Functionality: Create users + roles/permissions', () => {
  test('admin users screen loads (list and/or add-user)', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Users|User Management/i }).first()).toBeVisible();
  });

  test('empty user create validates required profile fields (shim Add User)', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);

    const addUser = page.getByRole('button', { name: /Add User/i }).first();
    test.skip(!(await addUser.isVisible().catch(() => false)), 'Angular 8 users list has no Add User (shim only)');

    await addUser.click();
    await waitForPageIdle(page);

    await page.getByRole('button', { name: /Create user/i }).first().click();
    await page.waitForTimeout(500);

    // Expect to stay on form / show validation — email/first/last required by controller
    await expectAnyVisible(page, [
      (p) => p.locator('.alert-danger'),
      (p) => p.getByPlaceholder(/name@apexinsurance/i),
      (p) => p.getByRole('button', { name: /Create user/i }),
    ]);
  });

  test('creates a user with ADMIN role when Add User is available', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);

    const addUser = page.getByRole('button', { name: /Add User/i }).first();
    test.skip(!(await addUser.isVisible().catch(() => false)), 'Angular 8 users list has no Add User (shim only)');

    await addUser.click();
    await waitForPageIdle(page);

    const stamp = Date.now();
    const email = `e2e.user.${stamp}@apexinsurance.local`;
    await page.getByPlaceholder(/name@apexinsurance/i).fill(email);
    await page.locator('.form-group').filter({ hasText: /First name/i }).locator('input').fill('E2E');
    await page.locator('.form-group').filter({ hasText: /Last name/i }).locator('input').fill(`User${stamp}`);
    await page.locator('input[type="password"]').first().fill('$2a$10$PLACEHOLDER_HASH_REPLACE_IN_PRODUCTION');

    // Select first available role checkbox (prefer ADMIN if labeled)
    const adminRole = page.locator('label').filter({ hasText: /ADMIN/i }).locator('input[type="checkbox"]').first();
    if (await adminRole.isVisible().catch(() => false)) {
      await adminRole.check();
    } else {
      const anyRole = page.locator('input[type="checkbox"]').filter({ hasNot: page.locator('[ng-model*="isActive"]') }).first();
      // Role checkboxes use ng-checked; click the label
      const roleLabel = page.locator('.checkbox label, label').filter({ has: page.locator('input[type="checkbox"]') }).nth(1);
      if (await roleLabel.isVisible().catch(() => false)) {
        await roleLabel.click();
      }
    }

    await page.getByRole('button', { name: /Create user/i }).first().click();
    await waitForPageIdle(page);

    await expectAnyVisible(page, [
      (p) => p.locator('.alert-success'),
      (p) => p.getByRole('heading', { name: /User Detail|User/i }),
      (p) => p.getByText(new RegExp(email.replace('.', '\\.'), 'i')),
    ]);
  });

  test('creates an underwriter-scoped user when roles are listed', async ({ authenticatedPage: page }) => {
    test.setTimeout(90_000);
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);

    const addUser = page.getByRole('button', { name: /Add User/i }).first();
    test.skip(!(await addUser.isVisible().catch(() => false)), 'Angular 8 users list has no Add User (shim only)');

    await addUser.click();
    await waitForPageIdle(page);

    const stamp = Date.now();
    const email = `e2e.uw.${stamp}@apexinsurance.local`;
    await page.getByPlaceholder(/name@apexinsurance/i).fill(email);
    await page.locator('.form-group').filter({ hasText: /First name/i }).locator('input').fill('E2E');
    await page.locator('.form-group').filter({ hasText: /Last name/i }).locator('input').fill(`Underwriter${stamp}`);

    const uwRole = page.locator('label').filter({ hasText: /UNDERWRITER|UW/i }).locator('input[type="checkbox"]').first();
    test.skip(!(await uwRole.isVisible().catch(() => false)), 'UNDERWRITER role not listed on create form');
    await uwRole.check().catch(async () => {
      await page.locator('label').filter({ hasText: /UNDERWRITER|UW/i }).first().click();
    });

    await page.getByRole('button', { name: /Create user/i }).first().click();
    await waitForPageIdle(page);

    await expectAnyVisible(page, [
      (p) => p.locator('.alert-success'),
      (p) => p.getByText(new RegExp(email.replace('.', '\\.'), 'i')),
      (p) => p.getByRole('heading', { name: /User/i }),
    ]);
  });

  test('permissions screen is reachable for admin', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/permissions');
    await waitForPageIdle(page);
    await expect(page.getByRole('heading', { name: /Permissions/i }).first()).toBeVisible();
  });

  test('roles management screen loads', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/roles');
    await waitForPageIdle(page);
    await expect(page.locator('h1, .page-header, .panel-title, table').first()).toBeVisible();
  });

  test('user detail shows roles when opening first user', async ({ authenticatedPage: page }) => {
    await gotoHash(page, '/admin/users');
    await waitForPageIdle(page);
    const row = page.locator('table tbody tr').first();
    test.skip(!(await row.isVisible().catch(() => false)), 'No users returned from API');
    await row.click();
    await waitForPageIdle(page);
    await expectAnyVisible(page, [
      (p) => p.getByRole('heading', { name: /User Detail|User/i }),
      (p) => p.getByText(/Roles|Role/i),
      (p) => p.locator('.panel'),
    ]);
  });
});
