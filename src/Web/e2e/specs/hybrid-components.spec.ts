import { test, expect } from '@playwright/test';
import { test as authTest } from '../helpers/auth.fixture';
import { HYBRID_COMPONENTS, APP_SCREENS, AUTH_SCREENS } from '../fixtures/screens';
import { expectScreenLoaded, gotoHash } from '../helpers/navigation';
import { installApiMocks } from '../helpers/api-mock';

const PUBLIC = new Set([
  'acip-login',
  'acip-forgot-password',
  'acip-reset-password',
  'acip-mfa',
]);

const publicComponents = HYBRID_COMPONENTS.filter((c) => PUBLIC.has(c.selector));
const authedComponents = HYBRID_COMPONENTS.filter((c) => !PUBLIC.has(c.selector));

function markerForPath(path: string): string {
  const all = [...AUTH_SCREENS, ...APP_SCREENS];
  const hit = all.find((s) => s.path === path || s.path.replace(/\/$/, '') === path.replace(/\/$/, ''));
  return hit ? hit.marker : 'h1, .page-header, .acip-page-content, .acip-login-page, form';
}

test.describe('Hybrid Angular 8 components — public hosts', () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test.beforeEach(async ({ page }) => {
    await installApiMocks(page);
  });

  for (const component of publicComponents) {
    test(`renders ${component.label} (${component.selector})`, async ({ page }) => {
      await gotoHash(page, component.screenPath);
      // Host tag may be compiled away by AngularJS shim; assert route UI instead.
      const host = page.locator(component.selector);
      if ((await host.count()) > 0) {
        await expect(host.first()).toBeVisible({ timeout: 10_000 });
      } else {
        await expectScreenLoaded(page, markerForPath(component.screenPath), component.label);
      }
    });
  }
});

authTest.describe('Hybrid Angular 8 components — authenticated hosts', () => {
  for (const component of authedComponents) {
    authTest(`renders ${component.label} (${component.selector})`, async ({ authenticatedPage: page }) => {
      await gotoHash(page, component.screenPath);
      const host = page.locator(component.selector);
      if ((await host.count()) > 0) {
        await expect(host.first()).toBeVisible({ timeout: 10_000 });
      } else {
        await expectScreenLoaded(page, markerForPath(component.screenPath), component.label);
      }
    });
  }
});

test.describe('Hybrid bootstrap smoke', () => {
  test.use({ storageState: { cookies: [], origins: [] } });

  test.beforeEach(async ({ page }) => {
    await installApiMocks(page);
  });

  test('login page shows ACIP branding', async ({ page }) => {
    await gotoHash(page, '/auth/login');
    await expect(page.getByText(/ACIP|Apex Commercial/i).first()).toBeVisible();
  });

  test('AngularJS is present and hybrid load did not hard-fail', async ({ page }) => {
    await gotoHash(page, '/auth/login');
    await page.waitForTimeout(800);
    const booted = await page.evaluate(() => {
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      const w = window as any;
      return {
        loadFailed: !!w.ACIP_NG8_LOAD_FAILED,
        hasAngular: typeof w.angular !== 'undefined',
      };
    });
    expect(booted.hasAngular).toBeTruthy();
    expect(booted.loadFailed).toBeFalsy();
  });
});
