import type { APIRequestContext, Page, Route } from '@playwright/test';
import { DEMO_ADMIN } from '../fixtures/credentials';

/** Admin session user — ADMIN role bypasses permission checks. */
export const E2E_ADMIN_USER = {
  userId: '00000000-0000-0000-0000-000000000001',
  userName: DEMO_ADMIN.username,
  email: DEMO_ADMIN.username,
  displayName: 'Mary Johnson (E2E)',
  roles: ['ADMIN'],
  permissions: [] as string[],
  homeState: 'app.dashboard.executive',
};

export const E2E_AUTH_TOKEN = 'e2e-playwright-token';
export const E2E_REFRESH_TOKEN = 'e2e-playwright-refresh';

export const E2E_LOGIN_SUCCESS = {
  token: E2E_AUTH_TOKEN,
  refreshToken: E2E_REFRESH_TOKEN,
  userId: E2E_ADMIN_USER.userId,
  userName: E2E_ADMIN_USER.userName,
  email: E2E_ADMIN_USER.email,
  displayName: E2E_ADMIN_USER.displayName,
  roles: E2E_ADMIN_USER.roles,
  permissions: E2E_ADMIN_USER.permissions,
  homeState: E2E_ADMIN_USER.homeState,
  requiresMfa: false,
};

const API_HOST = process.env.ACIP_API_HOST || 'http://localhost:8080';

/** Live API is the default. Set ACIP_E2E_MOCK_API=1 to force mocks. */
export function useLiveApi(): boolean {
  if (process.env.ACIP_E2E_MOCK_API === '1') return false;
  if (process.env.ACIP_E2E_LIVE_API === '0') return false;
  return true;
}

/**
 * Mock /api/* when ACIP_E2E_MOCK_API=1 (offline / SQL unavailable).
 */
export async function installApiMocks(page: Page): Promise<void> {
  if (useLiveApi()) return;

  await page.route('**/api/**', async (route: Route) => {
    const req = route.request();
    const url = req.url();
    const method = req.method().toUpperCase();

    if (method === 'OPTIONS') {
      await route.fulfill({
        status: 204,
        headers: {
          'Access-Control-Allow-Origin': '*',
          'Access-Control-Allow-Headers': '*',
          'Access-Control-Allow-Methods': '*',
        },
      });
      return;
    }

    const json = (body: unknown, status = 200) =>
      route.fulfill({
        status,
        contentType: 'application/json',
        headers: { 'Access-Control-Allow-Origin': '*' },
        body: JSON.stringify(body),
      });

    if (url.includes('/api/auth/login') && method === 'POST') {
      const post = req.postDataJSON() as Record<string, unknown> | null;
      if (post && (post._mfaComplete || post.challengeId)) {
        await json(E2E_LOGIN_SUCCESS);
        return;
      }
      await json({ requiresMfa: true, challengeId: 'e2e-challenge', mfaRequired: true });
      return;
    }

    if (url.includes('/api/auth/mfa') && method === 'POST') {
      await json(E2E_LOGIN_SUCCESS);
      return;
    }

    if (url.includes('/password-reset/validate')) {
      await json({ valid: false, message: 'E2E dummy token' }, 400);
      return;
    }

    if (url.includes('/password-reset')) {
      await json({ success: true, message: 'E2E mocked reset' });
      return;
    }

    if (method === 'GET') {
      await json({
        items: [],
        data: [],
        results: [],
        value: [],
        totalCount: 0,
        count: 0,
      });
      return;
    }

    await json({ success: true });
  });
}

export async function seedAdminSession(page: Page, session?: {
  token: string;
  refreshToken?: string;
  user: Record<string, unknown>;
}): Promise<void> {
  const token = session?.token || E2E_AUTH_TOKEN;
  const refresh = session?.refreshToken || E2E_REFRESH_TOKEN;
  const userJson = JSON.stringify(session?.user || E2E_ADMIN_USER);

  await page.addInitScript(
    ({ token: t, refresh: r, userJson: user }) => {
      try {
        localStorage.setItem('acip_auth_token', t);
        localStorage.setItem('acip_refresh_token', r);
        localStorage.setItem('acip_user_profile', user);
      } catch (e) { /* ignore */ }

      const setCookie = (name: string, value: string) => {
        document.cookie = `${name}=${encodeURIComponent(value)}; path=/; SameSite=Lax`;
      };
      setCookie('acip_auth_token', t);
      setCookie('acip_refresh_token', r);
      setCookie('acip_user_profile', user);
    },
    { token, refresh, userJson }
  );

  await page.context().addCookies([
    { name: 'acip_auth_token', value: token, domain: 'localhost', path: '/' },
    { name: 'acip_refresh_token', value: refresh, domain: 'localhost', path: '/' },
    { name: 'acip_user_profile', value: userJson, domain: 'localhost', path: '/' },
  ]);
}

function pick<T>(obj: Record<string, unknown>, keys: string[]): T | undefined {
  for (const k of keys) {
    if (obj[k] !== undefined && obj[k] !== null) return obj[k] as T;
  }
  return undefined;
}

/**
 * Authenticate against the real API (login + MFA) and return session payload.
 */
export async function fetchLiveAdminSession(
  request: APIRequestContext
): Promise<{ token: string; refreshToken?: string; user: Record<string, unknown> }> {
  const loginRes = await request.post(`${API_HOST}/api/auth/login`, {
    data: {
      UserName: DEMO_ADMIN.username,
      Password: DEMO_ADMIN.password,
      RememberMe: false,
      Domain: 'APEX',
    },
    timeout: 45_000,
  });
  if (!loginRes.ok()) {
    throw new Error(`Live login failed: HTTP ${loginRes.status()} ${await loginRes.text()}`);
  }
  const loginBody = (await loginRes.json()) as Record<string, unknown>;
  const requiresMfa = !!(loginBody.requiresMfa || loginBody.RequiresMfa || loginBody.mfaRequired);
  const challengeId = pick<string>(loginBody, ['challengeId', 'ChallengeId']);

  let finalBody = loginBody;
  if (requiresMfa) {
    const mfaRes = await request.post(`${API_HOST}/api/auth/mfa/verify`, {
      data: {
        Code: DEMO_ADMIN.mfaCode,
        ChallengeId: challengeId,
      },
      timeout: 45_000,
    });
    if (!mfaRes.ok()) {
      throw new Error(`Live MFA failed: HTTP ${mfaRes.status()} ${await mfaRes.text()}`);
    }
    finalBody = (await mfaRes.json()) as Record<string, unknown>;
  }

  const token = pick<string>(finalBody, ['token', 'Token', 'accessToken', 'AccessToken']);
  if (!token) {
    throw new Error(`Live auth response missing token: ${JSON.stringify(finalBody).slice(0, 400)}`);
  }

  const user = {
    userId: pick(finalBody, ['userId', 'UserId']) || E2E_ADMIN_USER.userId,
    userName: pick(finalBody, ['userName', 'UserName']) || DEMO_ADMIN.username,
    email: pick(finalBody, ['email', 'Email']) || DEMO_ADMIN.username,
    displayName: pick(finalBody, ['displayName', 'DisplayName']) || 'Mary Johnson',
    roles: pick<string[]>(finalBody, ['roles', 'Roles']) || ['ADMIN'],
    permissions: pick<string[]>(finalBody, ['permissions', 'Permissions']) || [],
    homeState: pick(finalBody, ['homeState', 'HomeState']) || 'app.dashboard.executive',
  };

  return {
    token,
    refreshToken: pick<string>(finalBody, ['refreshToken', 'RefreshToken']),
    user: user as Record<string, unknown>,
  };
}
