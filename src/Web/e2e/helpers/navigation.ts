import { expect, type Page } from '@playwright/test';
import { DEMO_ADMIN } from '../fixtures/credentials';
import {
  fetchLiveAdminSession,
  installApiMocks,
  seedAdminSession,
  useLiveApi,
} from './api-mock';

/** Hash-router URL for ui-router states. */
export function hashUrl(path: string): string {
  const normalized = path.startsWith('/') ? path : `/${path}`;
  return `/#!${normalized}`;
}

export async function gotoHash(page: Page, path: string): Promise<void> {
  await page.goto(hashUrl(path), { waitUntil: 'domcontentloaded' });
  await page.waitForTimeout(350);
}

/**
 * Prepare page for authenticated app navigation.
 * Live API (default): login+MFA via API, seed session cookies.
 * Mock mode (ACIP_E2E_MOCK_API=1): seed fake ADMIN session.
 */
export async function prepareAuthenticatedPage(page: Page): Promise<void> {
  await installApiMocks(page);

  if (useLiveApi()) {
    try {
      const session = await fetchLiveAdminSession(page.request);
      await seedAdminSession(page, session);
    } catch (err) {
      // Fallback to UI login if token API shape differs
      console.warn('[e2e] API login failed, falling back to UI login:', err);
      await loginAsAdmin(page);
      return;
    }
  } else {
    await seedAdminSession(page);
  }

  await gotoHash(page, '/dashboard/executive');
  await expect(page.locator('.acip-sidebar, .acip-main-layout, .acip-main-content').first()).toBeVisible({
    timeout: 25_000,
  });
  await expect(page.locator('#loginForm')).toHaveCount(0);
}

/**
 * Assert the screen rendered something meaningful.
 * `marker` is comma-separated selectors tried in order.
 */
export async function expectScreenLoaded(
  page: Page,
  marker: string,
  titleHint?: string
): Promise<void> {
  if (titleHint && !/sign in|login|forgot|reset|mfa|multi-factor/i.test(titleHint)) {
    const loginVisible = await page
      .locator('#loginForm, .acip-login-page #username')
      .first()
      .isVisible()
      .catch(() => false);
    expect(loginVisible, `Redirected to login while opening ${titleHint}`).toBeFalsy();
  }

  const selectors = marker.split(',').map((s) => s.trim()).filter(Boolean);
  const deadline = Date.now() + 12_000;

  while (Date.now() < deadline) {
    for (const sel of selectors) {
      if (await page.locator(sel).first().isVisible().catch(() => false)) {
        return;
      }
    }
    await page.waitForTimeout(200);
  }

  expect(false, `Expected one of [${selectors.join(' | ')}] for ${titleHint || 'screen'}`).toBeTruthy();
}

export async function expectNoFatalBlank(page: Page): Promise<void> {
  const bodyText = (await page.locator('body').innerText()).trim();
  expect(bodyText.length, 'Body should not be empty').toBeGreaterThan(0);
}

/** Wait until loading spinners clear (best-effort). */
export async function waitForPageIdle(page: Page): Promise<void> {
  const spinner = page.locator('.acip-spin, .gly-spin, text=Loading').first();
  if (await spinner.isVisible().catch(() => false)) {
    await spinner.waitFor({ state: 'hidden', timeout: 20_000 }).catch(() => null);
  }
  await page.waitForTimeout(200);
}

/** UI login + MFA (respects live/mock API mode). */
export async function loginAsAdmin(page: Page): Promise<void> {
  await installApiMocks(page);
  await gotoHash(page, '/auth/login');
  await expect(page.locator('#username, input[formcontrolname="username"]').first()).toBeVisible({
    timeout: 20_000,
  });

  await page.locator('#username, input[formcontrolname="username"]').first().fill(DEMO_ADMIN.username);
  await page.locator('#password, input[formcontrolname="password"]').first().fill(DEMO_ADMIN.password);
  await page.locator('#loginForm button[type="submit"], button:has-text("Sign In")').first().click();

  const mfaInput = page.locator('#mfaCode, input[formcontrolname="code"], acip-mfa input').first();
  const shell = page.locator('.acip-sidebar, .acip-main-layout, .acip-main-content').first();

  await Promise.race([
    mfaInput.waitFor({ state: 'visible', timeout: 20_000 }),
    shell.waitFor({ state: 'visible', timeout: 20_000 }),
  ]).catch(() => null);

  if (await mfaInput.isVisible().catch(() => false)) {
    await mfaInput.fill(DEMO_ADMIN.mfaCode);
    // Shim uses "Verify & Continue"; Angular 8 uses "Verify"
    await page.locator('form[name="mfaForm"] button[type="submit"], button:has-text("Verify")').first().click();
  }

  await expect(shell, 'Authenticated shell should appear after login').toBeVisible({ timeout: 25_000 });
  await expect(page.locator('#loginForm')).toHaveCount(0);
}
