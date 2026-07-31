/** Shared API / session constants mirrored from AngularJS ACIP_* constants. */
export const ACIP_API = {
  BASE_URL: 'http://localhost:8080/api',
  AUTH_URL: 'http://localhost:8080/api/auth',
  TIMEOUT_MS: 30000
};

export const ACIP_SESSION = {
  TOKEN_KEY: 'acip_auth_token',
  USER_KEY: 'acip_user_profile',
  REFRESH_KEY: 'acip_refresh_token',
  IDLE_TIMEOUT_MINUTES: 30,
  WARNING_BEFORE_LOGOUT_MINUTES: 5
};

export const ACIP_FEATURE_FLAGS = {
  ENABLE_MFA: true,
  ENABLE_DASHBOARD_DEMO_FALLBACK: false,
  ENABLE_DOCUMENT_OCR: false,
  ENABLE_GLOBAL_SEARCH: true
};
