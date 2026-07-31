import { test, expect } from '@playwright/test';
import { AUTH_SCREENS } from '../fixtures/screens';
import { DEMO_ADMIN } from '../fixtures/credentials';
import { expectScreenLoaded, gotoHash, loginAsAdmin } from '../helpers/navigation';
import { installApiMocks } from '../helpers/api-mock';

test.describe('Auth screens', () => {
  test.beforeEach(async ({ page }) => {
    await installApiMocks(page);
  });

  for (const screen of AUTH_SCREENS) {
    test(`loads ${screen.state} (${screen.title})`, async ({ page }) => {
      await gotoHash(page, screen.path);
      await expectScreenLoaded(page, screen.marker, screen.title);
    });
  }

  test('login form validates required fields', async ({ page }) => {
    await gotoHash(page, '/auth/login');
    await expect(page.locator('#loginForm')).toBeVisible();
    await expect(page.getByText(/Angular 8|ngUpgrade|ACIP/i).first()).toBeVisible();

    const submit = page.locator('#loginForm button[type="submit"]');
    await expect(submit).toBeDisabled();

    await page.locator('#username').fill(DEMO_ADMIN.username);
    await page.locator('#password').fill(DEMO_ADMIN.password);
    await expect(submit).toBeEnabled();
  });

  test('forgot-password form is interactive', async ({ page }) => {
    await gotoHash(page, '/auth/forgot-password');
    await expect(page.locator('acip-forgot-password, .acip-login-page').first()).toBeVisible();
    const email = page
      .locator('#identifier, input[formcontrolname="email"], input[type="email"], input[name="identifier"]')
      .first();
    await email.fill('e2e@apexinsurance.local');
    await expect(email).toHaveValue('e2e@apexinsurance.local');
  });

  test('full login + MFA reaches authenticated shell', async ({ page }) => {
    await loginAsAdmin(page);
    await expect(page.locator('.acip-sidebar, .acip-main-layout').first()).toBeVisible();
    await expect(page.locator('#loginForm')).toHaveCount(0);
  });
});
