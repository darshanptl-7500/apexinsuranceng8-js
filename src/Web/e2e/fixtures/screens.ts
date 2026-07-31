/**
 * Leaf UI screens derived from app/app.routes.js.
 * Detail routes that need real IDs are marked requiresId and exercised via list→click when possible.
 */
export type RuntimeKind = 'angular8' | 'angularjs';

export interface ScreenDef {
  /** ui-router state name */
  state: string;
  /** Hash path after #! (absolute from root) */
  path: string;
  title: string;
  kind: RuntimeKind;
  /** CSS selector that should appear when the screen loads */
  marker: string;
  /** Skip direct navigation (needs seeded entity id) */
  requiresId?: boolean;
  /** Public / no auth */
  public?: boolean;
}

/** Public auth screens */
export const AUTH_SCREENS: ScreenDef[] = [
  {
    state: 'auth.login',
    path: '/auth/login',
    title: 'Sign In',
    kind: 'angular8',
    marker: 'acip-login, #loginForm, .acip-login-page',
    public: true,
  },
  {
    state: 'auth.forgotPassword',
    path: '/auth/forgot-password',
    title: 'Forgot Password',
    kind: 'angular8',
    marker: 'acip-forgot-password, .acip-login-page, #identifier, form',
    public: true,
  },
  {
    state: 'auth.resetPassword',
    path: '/auth/reset-password/e2e-dummy-token',
    title: 'Reset Password',
    kind: 'angular8',
    // Invalid token may hide the form and only show an error — host/shell is enough.
    marker: 'acip-reset-password, .acip-login-page, .acip-login-panel, .alert',
    public: true,
  },
  {
    state: 'auth.mfa',
    path: '/auth/mfa',
    title: 'Multi-Factor Authentication',
    kind: 'angular8',
    marker: 'acip-mfa, .acip-login-page, form',
    public: true,
  },
];

/** Authenticated list / create / catalog screens (no entity id required). */
export const APP_SCREENS: ScreenDef[] = [
  // Dashboards (AngularJS)
  {
    state: 'app.dashboard.executive',
    path: '/dashboard/executive',
    title: 'Executive Dashboard',
    kind: 'angularjs',
    marker: '.acip-executive-dashboard, .page-header h1, .acip-stat-card, .acip-page-content',
  },
  {
    state: 'app.dashboard.underwriter',
    path: '/dashboard/underwriter',
    title: 'Underwriter Dashboard',
    kind: 'angularjs',
    marker: '.page-header h1, .acip-stat-card, canvas, .acip-page-content',
  },
  {
    state: 'app.dashboard.newSubmission',
    path: '/dashboard/new-submission',
    title: 'New Submission',
    kind: 'angularjs',
    marker: 'form, .page-header h1, .acip-page-content',
  },
  {
    state: 'app.dashboard.claims',
    path: '/dashboard/claims',
    title: 'Claims Dashboard',
    kind: 'angularjs',
    marker: '.page-header h1, .acip-stat-card, canvas, .acip-page-content',
  },
  {
    state: 'app.dashboard.broker',
    path: '/dashboard/broker',
    title: 'Broker Dashboard',
    kind: 'angularjs',
    marker: '.page-header h1, .acip-stat-card, canvas, .acip-page-content',
  },
  {
    state: 'app.dashboard.newQuote',
    path: '/dashboard/new-quote',
    title: 'New Quote',
    kind: 'angularjs',
    marker: 'form, .page-header h1, .acip-page-content',
  },
  {
    state: 'app.dashboard.workQueue',
    path: '/dashboard/work-queue',
    title: 'Work Queue',
    kind: 'angularjs',
    marker: '.page-header h1, table, .list-group, .acip-page-content',
  },
  {
    state: 'app.dashboard.newTask',
    path: '/dashboard/work-queue/new',
    title: 'New Task',
    kind: 'angularjs',
    marker: 'form, .page-header h1, .acip-page-content',
  },

  // Customers (hybrid)
  {
    state: 'app.customers.list',
    path: '/customers/',
    title: 'Customers',
    kind: 'angular8',
    marker: 'acip-customers-list, h1, .page-header, .acip-page-content, table',
  },
  {
    state: 'app.customers.create',
    path: '/customers/new',
    title: 'New Customer',
    kind: 'angular8',
    marker: 'acip-customer-create, h1, form, .page-header, .acip-page-content',
  },

  // Brokers (hybrid)
  {
    state: 'app.brokers.list',
    path: '/brokers/',
    title: 'Brokers',
    kind: 'angular8',
    marker: 'acip-brokers-list, h1',
  },
  {
    state: 'app.brokers.detail',
    path: '/brokers/00000000-0000-0000-0000-000000000001',
    title: 'Broker Detail',
    kind: 'angular8',
    marker: 'acip-broker-detail, h1',
    requiresId: true,
  },

  // Policies (AngularJS)
  {
    state: 'app.policies.list',
    path: '/policies/',
    title: 'Policies',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.policies.create',
    path: '/policies/new',
    title: 'New Policy',
    kind: 'angularjs',
    marker: 'form, .page-header, h1',
  },
  {
    state: 'app.policies.compare',
    path: '/policies/compare',
    title: 'Policy Comparison',
    kind: 'angularjs',
    marker: '.page-header, h1, form',
  },

  // Underwriting (AngularJS)
  {
    state: 'app.underwriting.queue',
    path: '/underwriting/queue',
    title: 'Underwriting Queue',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.underwriting.create',
    path: '/underwriting/new',
    title: 'New Submission',
    kind: 'angularjs',
    marker: 'form, .page-header, h1',
  },

  // Claims (AngularJS)
  {
    state: 'app.claims.list',
    path: '/claims/',
    title: 'Claims',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.claims.create',
    path: '/claims/new',
    title: 'New Claim',
    kind: 'angularjs',
    marker: 'form, .page-header, h1',
  },
  {
    state: 'app.claims.fnol',
    path: '/claims/fnol/new',
    title: 'First Notice of Loss',
    kind: 'angularjs',
    marker: 'form, .page-header, h1',
  },

  // Billing (hybrid)
  {
    state: 'app.billing.invoices',
    path: '/billing/invoices',
    title: 'Invoices',
    kind: 'angular8',
    marker: 'acip-invoices-list, h1',
  },
  {
    state: 'app.billing.invoiceDetail',
    path: '/billing/invoices/00000000-0000-0000-0000-000000000001',
    title: 'Invoice Detail',
    kind: 'angular8',
    marker: 'acip-invoice-detail, h1',
    requiresId: true,
  },
  {
    state: 'app.billing.payments',
    path: '/billing/payments',
    title: 'Payments',
    kind: 'angular8',
    marker: 'acip-payments-list, h1',
  },
  {
    state: 'app.billing.aging',
    path: '/billing/aging',
    title: 'Accounts Receivable Aging',
    kind: 'angular8',
    marker: 'acip-ar-aging, h1',
  },

  // Documents (hybrid)
  {
    state: 'app.documents.library',
    path: '/documents/',
    title: 'Document Library',
    kind: 'angular8',
    marker: 'acip-documents-list, h1',
  },
  {
    state: 'app.documents.upload',
    path: '/documents/upload',
    title: 'Upload Documents',
    kind: 'angular8',
    marker: 'acip-document-upload, h1',
  },
  {
    state: 'app.documents.ocrQueue',
    path: '/documents/ocr-queue',
    title: 'OCR Queue',
    kind: 'angular8',
    marker: 'acip-ocr-queue, h1',
  },
  {
    state: 'app.documents.viewer',
    path: '/documents/view/00000000-0000-0000-0000-000000000001',
    title: 'Document Viewer',
    kind: 'angular8',
    marker: 'acip-document-detail, h1',
    requiresId: true,
  },

  // Workflow (AngularJS)
  {
    state: 'app.workflow.tasks',
    path: '/workflow/tasks',
    title: 'My Tasks',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.workflow.create',
    path: '/workflow/tasks/new',
    title: 'New Task',
    kind: 'angularjs',
    marker: 'form, .page-header, h1',
  },
  {
    state: 'app.workflow.sla',
    path: '/workflow/sla',
    title: 'SLA Monitor',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.workflow.designer',
    path: '/workflow/designer',
    title: 'Workflow Definitions',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },

  // Reports (hybrid)
  {
    state: 'app.reports.catalog',
    path: '/reports/',
    title: 'Reports',
    kind: 'angular8',
    marker: 'acip-report-catalog, h1',
  },
  {
    state: 'app.reports.scheduled',
    path: '/reports/scheduled',
    title: 'Scheduled Reports',
    kind: 'angular8',
    marker: 'acip-scheduled-reports, h1',
  },
  {
    state: 'app.reports.viewer',
    path: '/reports/00000000-0000-0000-0000-000000000001',
    title: 'Report Viewer',
    kind: 'angular8',
    marker: 'acip-report-viewer, h1',
    requiresId: true,
  },

  // Admin
  {
    state: 'app.admin.users',
    path: '/admin/users',
    title: 'User Management',
    kind: 'angular8',
    marker: 'acip-admin-users, h1',
  },
  {
    state: 'app.admin.userDetail',
    path: '/admin/users/00000000-0000-0000-0000-000000000001',
    title: 'User Detail',
    kind: 'angular8',
    marker: 'acip-admin-user-detail, h1',
    requiresId: true,
  },
  {
    state: 'app.admin.roles',
    path: '/admin/roles',
    title: 'Role Management',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.admin.featureFlags',
    path: '/admin/feature-flags',
    title: 'Feature Flags',
    kind: 'angularjs',
    marker: '.page-header, h1, table',
  },
  {
    state: 'app.admin.permissions',
    path: '/admin/permissions',
    title: 'Permissions',
    kind: 'angular8',
    marker: 'acip-admin-permissions, h1',
  },
  {
    state: 'app.admin.system',
    path: '/admin/system',
    title: 'System Configuration',
    kind: 'angular8',
    marker: 'acip-admin-system, h1',
  },

  // Notifications (hybrid)
  {
    state: 'app.notifications.center',
    path: '/notifications/',
    title: 'Notifications',
    kind: 'angular8',
    marker: 'acip-notification-center, h1',
  },
  {
    state: 'app.notifications.templates',
    path: '/notifications/templates',
    title: 'Email Templates',
    kind: 'angular8',
    marker: 'acip-email-templates, h1',
  },

  // Audit (hybrid)
  {
    state: 'app.audit.log',
    path: '/audit/log',
    title: 'Audit Log',
    kind: 'angular8',
    marker: 'acip-audit-log, h1',
  },
  {
    state: 'app.audit.loginHistory',
    path: '/audit/login-history',
    title: 'Login History',
    kind: 'angular8',
    marker: 'acip-login-history, h1',
  },
  {
    state: 'app.audit.compliance',
    path: '/audit/compliance',
    title: 'Compliance Reports',
    kind: 'angular8',
    marker: 'acip-compliance-reports, h1',
  },

  // Search (AngularJS)
  {
    state: 'app.search.global',
    path: '/search/',
    title: 'Global Search',
    kind: 'angularjs',
    marker: '.page-header, h1, form, input',
  },
  {
    state: 'app.search.saved',
    path: '/search/saved',
    title: 'Saved Searches',
    kind: 'angularjs',
    marker: '.page-header, h1, table, .list-group',
  },

  // Integrations (hybrid)
  {
    state: 'app.integrations.health',
    path: '/integrations/health',
    title: 'Integration Health',
    kind: 'angular8',
    marker: 'acip-integration-health, .panel-title, table, .acip-panel, .acip-page-content',
  },

  // Workbench (AngularJS)
  {
    state: 'app.workspace.home',
    path: '/workspace',
    title: 'My Workspace',
    kind: 'angularjs',
    marker: '.page-header, h1, .acip-workspace, .panel',
  },
  {
    state: 'app.workbench.record',
    path: '/workbench/customer/00000000-0000-0000-0000-000000000001/overview',
    title: 'Workbench',
    kind: 'angularjs',
    marker: '.acip-workbench, .page-header, h1, .nav-tabs',
    requiresId: true,
  },
];

/** Downgraded Angular 8 host elements expected somewhere in the app. */
export const HYBRID_COMPONENTS: { selector: string; screenPath: string; label: string }[] = [
  { selector: 'acip-login', screenPath: '/auth/login', label: 'Login' },
  { selector: 'acip-forgot-password', screenPath: '/auth/forgot-password', label: 'Forgot Password' },
  { selector: 'acip-reset-password', screenPath: '/auth/reset-password/e2e-token', label: 'Reset Password' },
  { selector: 'acip-mfa', screenPath: '/auth/mfa', label: 'MFA' },
  { selector: 'acip-customers-list', screenPath: '/customers/', label: 'Customers List' },
  { selector: 'acip-customer-create', screenPath: '/customers/new', label: 'Customer Create' },
  { selector: 'acip-brokers-list', screenPath: '/brokers/', label: 'Brokers List' },
  { selector: 'acip-broker-detail', screenPath: '/brokers/00000000-0000-0000-0000-000000000001', label: 'Broker Detail' },
  { selector: 'acip-invoices-list', screenPath: '/billing/invoices', label: 'Invoices' },
  { selector: 'acip-invoice-detail', screenPath: '/billing/invoices/00000000-0000-0000-0000-000000000001', label: 'Invoice Detail' },
  { selector: 'acip-payments-list', screenPath: '/billing/payments', label: 'Payments' },
  { selector: 'acip-ar-aging', screenPath: '/billing/aging', label: 'AR Aging' },
  { selector: 'acip-documents-list', screenPath: '/documents/', label: 'Documents' },
  { selector: 'acip-document-upload', screenPath: '/documents/upload', label: 'Document Upload' },
  { selector: 'acip-ocr-queue', screenPath: '/documents/ocr-queue', label: 'OCR Queue' },
  { selector: 'acip-document-detail', screenPath: '/documents/view/00000000-0000-0000-0000-000000000001', label: 'Document Detail' },
  { selector: 'acip-report-catalog', screenPath: '/reports/', label: 'Report Catalog' },
  { selector: 'acip-scheduled-reports', screenPath: '/reports/scheduled', label: 'Scheduled Reports' },
  { selector: 'acip-report-viewer', screenPath: '/reports/00000000-0000-0000-0000-000000000001', label: 'Report Viewer' },
  { selector: 'acip-admin-users', screenPath: '/admin/users', label: 'Admin Users' },
  { selector: 'acip-admin-user-detail', screenPath: '/admin/users/00000000-0000-0000-0000-000000000001', label: 'Admin User Detail' },
  { selector: 'acip-admin-permissions', screenPath: '/admin/permissions', label: 'Permissions' },
  { selector: 'acip-admin-system', screenPath: '/admin/system', label: 'System Config' },
  { selector: 'acip-notification-center', screenPath: '/notifications/', label: 'Notifications' },
  { selector: 'acip-email-templates', screenPath: '/notifications/templates', label: 'Email Templates' },
  { selector: 'acip-audit-log', screenPath: '/audit/log', label: 'Audit Log' },
  { selector: 'acip-login-history', screenPath: '/audit/login-history', label: 'Login History' },
  { selector: 'acip-compliance-reports', screenPath: '/audit/compliance', label: 'Compliance' },
  { selector: 'acip-integration-health', screenPath: '/integrations/health', label: 'Integration Health' },
];

export const DIRECT_NAV_SCREENS = APP_SCREENS.filter((s) => !s.requiresId);
export const ID_SCREENS = APP_SCREENS.filter((s) => s.requiresId);
