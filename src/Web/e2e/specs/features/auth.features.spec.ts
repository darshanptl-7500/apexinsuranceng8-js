import { test, expect } from '@playwright/test';
import { DEMO_ADMIN } from '../../fixtures/credentials';
import { gotoHash, loginAsAdmin } from '../../helpers/navigation';
import { fetchLiveAdminSession, installApiMocks } from '../../helpers/api-mock';
import { expectAnyVisible } from '../../helpers/assert';

test.describe('Feature: Auth flows (Angular)', () => {
  test.beforeEach(async ({ page }) => {
    await installApiMocks(page);
  });

  test('sign-in validates required fields then enables submit', async ({ page }) => {
    await gotoHash(page, '/auth/login');
    const submit = page.locator('#loginForm button[type="submit"]');
    await expect(submit).toBeDisabled();
    await page.locator('#username').fill(DEMO_ADMIN.username);
    await page.locator('#password').fill(DEMO_ADMIN.password);
    await expect(submit).toBeEnabled();
  });

  test('forgot password accepts identifier', async ({ page }) => {
    await gotoHash(page, '/auth/forgot-password');
    const input = page.locator('#identifier, input[formcontrolname="email"], input[name="identifier"]').first();
    await input.fill(DEMO_ADMIN.username);
    await expect(input).toHaveValue(DEMO_ADMIN.username);
    await expect(page.getByRole('button', { name: /Request reset|Send reset|Submit/i }).first()).toBeVisible();
  });

  test('reset password page handles invalid token gracefully', async ({ page }) => {
    await gotoHash(page, '/auth/reset-password/invalid-e2e-token');
    await expectAnyVisible(page, [
      (p) => p.locator('.acip-login-page'),
      (p) => p.locator('.alert'),
      (p) => p.locator('form'),
      (p) => p.getByText(/Reset password/i),
    ]);
  });

  test('live API login + MFA returns a bearer token', async ({ request }) => {
    const session = await fetchLiveAdminSession(request);
    expect(session.token.length).toBeGreaterThan(10);
    expect(session.user.userName || session.user.email).toBeTruthy();
  });

  test('UI login + MFA reaches authenticated shell', async ({ page }) => {
    test.setTimeout(90_000);
    await loginAsAdmin(page);
    await expect(page.locator('.acip-sidebar, .acip-main-layout').first()).toBeVisible();
    await expect(page.locator('#loginForm')).toHaveCount(0);
  });
});
