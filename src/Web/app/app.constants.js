'use strict';

/**
 * Application-wide constants and configuration values.
 * TODO(2020-01): Move feature flags to remote config service
 */
angular.module('apexApp')
  // Dev API host (IIS Express). Relative /api calls are rewritten by httpInterceptor.
  .constant('APP_CONSTANTS', {
    apiBase: 'http://localhost:8080/api',
    apiHost: 'http://localhost:8080'
  })
  .constant('ACIP_API', {
    BASE_URL: 'http://localhost:8080/api',
    AUTH_URL: 'http://localhost:8080/api/auth',
    POLICIES_URL: 'http://localhost:8080/api/policies',
    CLAIMS_URL: 'http://localhost:8080/api/claims',
    CUSTOMERS_URL: 'http://localhost:8080/api/customers',
    BROKERS_URL: 'http://localhost:8080/api/brokers',
    BILLING_URL: 'http://localhost:8080/api/invoices',
    DOCUMENTS_URL: 'http://localhost:8080/api/documents',
    WORKFLOW_URL: 'http://localhost:8080/api/workflow',
    REPORTS_URL: 'http://localhost:8080/api/reports',
    REPORTING_PORTAL_URL: 'http://localhost:56124',
    ADMIN_URL: 'http://localhost:8080/api/users',
    NOTIFICATIONS_URL: 'http://localhost:8080/api/notifications',
    AUDIT_URL: 'http://localhost:8080/api/audit',
    SEARCH_URL: 'http://localhost:8080/api/search',
    TIMEOUT_MS: 30000
  })
  .constant('ACIP_SESSION', {
    TOKEN_KEY: 'acip_auth_token',
    USER_KEY: 'acip_user_profile',
    REFRESH_KEY: 'acip_refresh_token',
    IDLE_TIMEOUT_MINUTES: 30,
    WARNING_BEFORE_LOGOUT_MINUTES: 5
  })
  .constant('ACIP_FEATURE_FLAGS', {
    ENABLE_MFA: true,
    ENABLE_NEW_UNDERWRITING_UI: false,
    ENABLE_BROKER_PORTAL_V2: false,
    ENABLE_CLAIMS_PHOTO_UPLOAD: true,
    ENABLE_EXECUTIVE_DASHBOARD: true,
    ENABLE_GLOBAL_SEARCH: true,
    ENABLE_AUDIT_TRAIL: true,
    ENABLE_WORKFLOW_DESIGNER: false,
    ENABLE_LEGACY_REPORTS: true,
    ENABLE_DOCUMENT_OCR: false,
    /** When true, dashboards may show hardcoded stub rows if the API fails. Default off (P0 #3). */
    ENABLE_DASHBOARD_DEMO_FALLBACK: false
  })
  .constant('ACIP_EVENTS', {
    SESSION_EXPIRED: 'acip:session:expired',
    SESSION_REFRESHED: 'acip:session:refreshed',
    USER_LOGGED_IN: 'acip:user:loggedIn',
    USER_LOGGED_OUT: 'acip:user:loggedOut',
    LOADING_START: 'acip:loading:start',
    LOADING_END: 'acip:loading:end',
    NOTIFICATION_RECEIVED: 'acip:notification:received',
    PERMISSION_DENIED: 'acip:permission:denied',
    ROUTE_CHANGE_START: 'acip:route:changeStart',
    ROUTE_CHANGE_SUCCESS: 'acip:route:changeSuccess'
  })
  .constant('ACIP_PERMISSIONS', {
    VIEW_DASHBOARD: 'dashboard.view',
    VIEW_POLICIES: 'policies.view',
    EDIT_POLICIES: 'policies.edit',
    VIEW_CLAIMS: 'claims.view',
    ADJUDICATE_CLAIMS: 'claims.adjudicate',
    VIEW_CUSTOMERS: 'customers.view',
    VIEW_BROKERS: 'brokers.view',
    VIEW_BILLING: 'billing.view',
    VIEW_REPORTS: 'reports.view',
    ADMIN_USERS: 'admin.users',
    ADMIN_SYSTEM: 'admin.system'
  });
