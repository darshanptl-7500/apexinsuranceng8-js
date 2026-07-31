'use strict';

/**
 * Central ui-router state configuration for Apex Commercial Insurance Platform.
 * FIXME(2020-06): This file is 400+ lines - split by domain module
 *
 * HYBRID MIGRATION (Angular 8 ngUpgrade):
 * States marked data.hybrid === 'angular8' host downgraded Angular components.
 * Remaining states continue to use AngularJS controllers / templateUrl.
 */
angular.module('apexApp')
  .config(['$stateProvider', function ($stateProvider) {

    var placeholder = 'views/shared/placeholder.html';

  // --- Root shell ---
    $stateProvider
      .state('app', {
        abstract: true,
        url: '',
        views: {
          root: {
            templateUrl: 'views/layout/main.html'
          }
        }
      });

    // ==================== AUTH ====================
    $stateProvider
      .state('auth', {
        abstract: true,
        url: '/auth',
        views: {
          root: {
            template: '<div ui-view class="acip-auth-container"></div>'
          }
        }
      })
      .state('auth.login', {
        url: '/login?expired',
        template: '<acip-login></acip-login>',
        data: { pageTitle: 'Sign In', public: true, hybrid: 'angular8' }
      })
      .state('auth.forgotPassword', {
        url: '/forgot-password?email',
        template: '<acip-forgot-password></acip-forgot-password>',
        data: { pageTitle: 'Forgot Password', public: true, module: 'auth', feature: 'Forgot Password', hybrid: 'angular8' }
      })
      .state('auth.resetPassword', {
        url: '/reset-password/:token',
        template: '<acip-reset-password></acip-reset-password>',
        data: { pageTitle: 'Reset Password', public: true, module: 'auth', feature: 'Reset Password', hybrid: 'angular8' }
      })
      .state('auth.mfa', {
        url: '/mfa?challengeId&mode',
        template: '<acip-mfa></acip-mfa>',
        data: { pageTitle: 'Multi-Factor Authentication', public: true, module: 'auth', feature: 'MFA Verification', hybrid: 'angular8' }
      });

    // ==================== DASHBOARD ====================
    $stateProvider
      .state('app.dashboard', {
        abstract: true,
        url: '/dashboard',
        template: '<div ui-view></div>',
        data: { permission: 'dashboard.view' }
      })
      .state('app.dashboard.executive', {
        url: '/executive',
        templateUrl: 'views/dashboard/executive.html',
        controller: 'DashboardController as dashboard',
        data: { pageTitle: 'Executive Dashboard', module: 'dashboard', feature: 'Executive Dashboard', permission: 'dashboard.executive' }
      })
      .state('app.dashboard.underwriter', {
        url: '/underwriter',
        templateUrl: 'views/dashboard/underwriter.html',
        controller: 'DashboardController as dashboard',
        data: { pageTitle: 'Underwriter Dashboard', module: 'dashboard', feature: 'Underwriter Dashboard', permission: 'dashboard.underwriter' }
      })
      .state('app.dashboard.newSubmission', {
        url: '/new-submission',
        templateUrl: 'views/underwriting/create.html',
        controller: 'SubmissionCreateController as vm',
        data: { pageTitle: 'New Submission', module: 'dashboard', feature: 'Create Submission', permission: 'dashboard.underwriter' }
      })
      .state('app.dashboard.claims', {
        url: '/claims',
        templateUrl: 'views/dashboard/claims.html',
        controller: 'DashboardController as dashboard',
        data: { pageTitle: 'Claims Dashboard', module: 'dashboard', feature: 'Claims Dashboard', permission: 'dashboard.claims' }
      })
      .state('app.dashboard.broker', {
        url: '/broker',
        templateUrl: 'views/dashboard/broker.html',
        controller: 'DashboardController as dashboard',
        data: { pageTitle: 'Broker Dashboard', module: 'dashboard', feature: 'Broker Dashboard', permission: 'dashboard.broker' }
      })
      .state('app.dashboard.newQuote', {
        url: '/new-quote?brokerId&brokerName&brokerCode',
        templateUrl: 'views/quotes/create.html',
        controller: 'QuoteCreateController as vm',
        data: { pageTitle: 'New Quote', module: 'dashboard', feature: 'Create Quote', permission: 'dashboard.broker' }
      })
      .state('app.dashboard.workQueue', {
        url: '/work-queue',
        templateUrl: 'views/dashboard/workQueue.html',
        controller: 'DashboardController as dashboard',
        data: { pageTitle: 'Work Queue', module: 'dashboard', feature: 'Work Queue', permission: 'dashboard.workQueue' }
      })
      .state('app.dashboard.newTask', {
        url: '/work-queue/new',
        templateUrl: 'views/workflow/create.html',
        controller: 'TaskCreateController as vm',
        data: { pageTitle: 'New Task', module: 'workflow', feature: 'Create Task', permission: 'dashboard.workQueue' }
      });

    // ==================== CUSTOMERS ====================
    $stateProvider
      .state('app.customers', {
        abstract: true,
        url: '/customers',
        template: '<div ui-view></div>',
        data: { permission: 'customers.view' }
      })
      .state('app.customers.list', {
        url: '/',
        template: '<acip-customers-list></acip-customers-list>',
        data: { pageTitle: 'Customers', module: 'customers', feature: 'Customer List', hybrid: 'angular8' }
      })
      .state('app.customers.create', {
        url: '/new',
        template: '<acip-customer-create></acip-customer-create>',
        data: { pageTitle: 'New Customer', module: 'customers', feature: 'Create Customer', hybrid: 'angular8' }
      })
      .state('app.customers.classic', {
        url: '/:customerId/classic',
        templateUrl: 'views/customers/detail.html',
        controller: 'CustomerDetailController as vm',
        data: { pageTitle: 'Customer Detail', module: 'customers', feature: 'Customer Detail (Classic)' }
      })
      .state('app.customers.detail', {
        url: '/:customerId',
        template: '<div class="text-muted" style="padding:24px">Opening unified workbench…</div>',
        controller: ['$state', '$stateParams', function ($state, $stateParams) {
          $state.go('app.workbench.record', {
            type: 'customer',
            id: $stateParams.customerId,
            tab: 'overview'
          }, { location: 'replace' });
        }],
        data: { pageTitle: 'Customer', module: 'customers', feature: 'Customer Detail' }
      });

    // ==================== BROKERS ====================
    $stateProvider
      .state('app.brokers', {
        abstract: true,
        url: '/brokers',
        template: '<div ui-view></div>',
        data: { permission: 'brokers.view' }
      })
      .state('app.brokers.list', {
        url: '/',
        template: '<acip-brokers-list></acip-brokers-list>',
        data: { pageTitle: 'Brokers', module: 'brokers', feature: 'Broker List', hybrid: 'angular8' }
      })
      .state('app.brokers.detail', {
        url: '/:brokerId',
        template: '<acip-broker-detail></acip-broker-detail>',
        data: { pageTitle: 'Broker Detail', module: 'brokers', feature: 'Broker Detail', hybrid: 'angular8' }
      });

    // ==================== POLICIES ====================
    $stateProvider
      .state('app.policies', {
        abstract: true,
        url: '/policies',
        template: '<div ui-view></div>',
        data: { permission: 'policies.view' }
      })
      .state('app.policies.list', {
        url: '/',
        templateUrl: 'views/policies/list.html',
        controller: 'PoliciesListController as vm',
        data: { pageTitle: 'Policies', module: 'policies', feature: 'Policy List' }
      })
      .state('app.policies.create', {
        url: '/new',
        templateUrl: 'views/policies/create.html',
        controller: 'PolicyCreateController as vm',
        data: { pageTitle: 'New Policy', module: 'policies', feature: 'Create Policy' }
      })
      .state('app.policies.compare', {
        url: '/compare?leftId&rightId',
        templateUrl: 'views/policies/compare.html',
        controller: 'PolicyCompareController as vm',
        data: { pageTitle: 'Policy Comparison', module: 'policies', feature: 'Policy Comparison' }
      })
      .state('app.policies.endorse', {
        url: '/:policyId/endorse',
        templateUrl: 'views/policies/endorse.html',
        controller: 'PolicyEndorseController as vm',
        data: { pageTitle: 'Mid-Term Adjustment', module: 'policies', feature: 'Policy Endorsement' }
      })
      .state('app.policies.classic', {
        url: '/:policyId/classic',
        templateUrl: 'views/policies/detail.html',
        controller: 'PolicyDetailController as vm',
        data: { pageTitle: 'Policy Detail', module: 'policies', feature: 'Policy Detail (Classic)' }
      })
      .state('app.policies.detail', {
        url: '/:policyId',
        template: '<div class="text-muted" style="padding:24px">Opening unified workbench…</div>',
        controller: ['$state', '$stateParams', function ($state, $stateParams) {
          $state.go('app.workbench.record', {
            type: 'policy',
            id: $stateParams.policyId,
            tab: 'overview'
          }, { location: 'replace' });
        }],
        data: { pageTitle: 'Policy', module: 'policies', feature: 'Policy Detail' }
      });

    // ==================== UNDERWRITING ====================
    $stateProvider
      .state('app.underwriting', {
        abstract: true,
        url: '/underwriting',
        template: '<div ui-view></div>',
        data: { permission: 'underwriting.view' }
      })
      .state('app.underwriting.queue', {
        url: '/queue',
        templateUrl: 'views/underwriting/queue.html',
        controller: 'UnderwritingQueueController as vm',
        data: { pageTitle: 'Underwriting Queue', module: 'underwriting', feature: 'Submission Queue' }
      })
      .state('app.underwriting.create', {
        url: '/new',
        templateUrl: 'views/underwriting/create.html',
        controller: 'SubmissionCreateController as vm',
        data: { pageTitle: 'New Submission', module: 'underwriting', feature: 'Create Submission' }
      })
      .state('app.underwriting.submission', {
        url: '/submission/:submissionId',
        templateUrl: 'views/underwriting/submission.html',
        controller: 'SubmissionDetailController as vm',
        data: { pageTitle: 'Submission Review', module: 'underwriting', feature: 'Submission Detail' }
      })
      .state('app.underwriting.rating', {
        url: '/rating/:submissionId',
        templateUrl: 'views/underwriting/rating.html',
        controller: 'RatingWorksheetController as vm',
        data: { pageTitle: 'Rating', module: 'underwriting', feature: 'Rating Engine' }
      })
      .state('app.underwriting.referralApproval', {
        url: '/referral/:referralId?submissionId',
        templateUrl: 'views/underwriting/referral.html',
        controller: 'ReferralDecideController as vm',
        data: { pageTitle: 'Referral Approval', module: 'underwriting', feature: 'Referral Approval' }
      });

    // ==================== CLAIMS ====================
    $stateProvider
      .state('app.claims', {
        abstract: true,
        url: '/claims',
        template: '<div ui-view></div>',
        data: { permission: 'claims.view' }
      })
      .state('app.claims.list', {
        url: '/',
        templateUrl: 'views/claims/list.html',
        controller: 'ClaimsListController as vm',
        data: { pageTitle: 'Claims', module: 'claims', feature: 'Claims List' }
      })
      .state('app.claims.create', {
        url: '/new',
        templateUrl: 'views/claims/create.html',
        controller: 'ClaimCreateController as vm',
        data: { pageTitle: 'New Claim', module: 'claims', feature: 'Create Claim', permission: 'claims.view' }
      })
      .state('app.claims.fnol', {
        url: '/fnol/new',
        templateUrl: 'views/claims/create.html',
        controller: 'ClaimCreateController as vm',
        data: { pageTitle: 'First Notice of Loss', module: 'claims', feature: 'FNOL', permission: 'claims.view' }
      })
      .state('app.claims.classic', {
        url: '/:claimId/classic',
        templateUrl: 'views/claims/detail.html',
        controller: 'ClaimDetailController as vm',
        data: { pageTitle: 'Claim Detail', module: 'claims', feature: 'Claim Detail (Classic)' }
      })
      .state('app.claims.detail', {
        url: '/:claimId',
        template: '<div class="text-muted" style="padding:24px">Opening unified workbench…</div>',
        controller: ['$state', '$stateParams', function ($state, $stateParams) {
          $state.go('app.workbench.record', {
            type: 'claim',
            id: $stateParams.claimId,
            tab: 'overview'
          }, { location: 'replace' });
        }],
        data: { pageTitle: 'Claim', module: 'claims', feature: 'Claim Detail' }
      });

    // ==================== BILLING ====================
    $stateProvider
      .state('app.billing', {
        abstract: true,
        url: '/billing',
        template: '<div ui-view></div>',
        data: { permission: 'billing.view' }
      })
      .state('app.billing.invoices', {
        url: '/invoices',
        template: '<acip-invoices-list></acip-invoices-list>',
        data: { pageTitle: 'Invoices', module: 'billing', feature: 'Invoice List', hybrid: 'angular8' }
      })
      .state('app.billing.invoiceDetail', {
        url: '/invoices/:invoiceId',
        template: '<acip-invoice-detail></acip-invoice-detail>',
        data: { pageTitle: 'Invoice Detail', module: 'billing', feature: 'Invoice Detail', hybrid: 'angular8' }
      })
      .state('app.billing.payments', {
        url: '/payments',
        template: '<acip-payments-list></acip-payments-list>',
        data: { pageTitle: 'Payments', module: 'billing', feature: 'Payment History', hybrid: 'angular8' }
      })
      .state('app.billing.aging', {
        url: '/aging',
        template: '<acip-ar-aging></acip-ar-aging>',
        data: { pageTitle: 'Accounts Receivable Aging', module: 'billing', feature: 'AR Aging', hybrid: 'angular8' }
      });

    // ==================== DOCUMENTS ====================
    $stateProvider
      .state('app.documents', {
        abstract: true,
        url: '/documents',
        template: '<div ui-view></div>',
        data: { permission: 'documents.view' }
      })
      .state('app.documents.library', {
        url: '/',
        template: '<acip-documents-list></acip-documents-list>',
        data: { pageTitle: 'Document Library', module: 'documents', feature: 'Document Library', hybrid: 'angular8' }
      })
      .state('app.documents.upload', {
        url: '/upload',
        template: '<acip-document-upload></acip-document-upload>',
        data: { pageTitle: 'Upload Documents', module: 'documents', feature: 'Document Upload', hybrid: 'angular8' }
      })
      .state('app.documents.ocrQueue', {
        url: '/ocr-queue',
        template: '<acip-ocr-queue></acip-ocr-queue>',
        data: { pageTitle: 'OCR Queue', module: 'documents', feature: 'OCR Queue', hybrid: 'angular8' }
      })
      .state('app.documents.viewer', {
        url: '/view/:documentId',
        template: '<acip-document-detail></acip-document-detail>',
        data: { pageTitle: 'Document Viewer', module: 'documents', feature: 'Document Viewer', hybrid: 'angular8' }
      });

    // ==================== WORKFLOW ====================
    $stateProvider
      .state('app.workflow', {
        abstract: true,
        url: '/workflow',
        template: '<div ui-view></div>',
        data: { permission: 'workflow.view' }
      })
      .state('app.workflow.tasks', {
        url: '/tasks',
        templateUrl: 'views/workflow/tasks.html',
        controller: 'WorkflowTasksListController as vm',
        data: { pageTitle: 'My Tasks', module: 'workflow', feature: 'Task List' }
      })
      .state('app.workflow.create', {
        url: '/tasks/new',
        templateUrl: 'views/workflow/create.html',
        controller: 'TaskCreateController as vm',
        data: { pageTitle: 'New Task', module: 'workflow', feature: 'Create Task' }
      })
      .state('app.workflow.sla', {
        url: '/sla',
        templateUrl: 'views/workflow/sla.html',
        controller: 'SlaMonitorController as vm',
        data: { pageTitle: 'SLA Monitor', module: 'workflow', feature: 'SLA Monitor' }
      })
      .state('app.workflow.designer', {
        url: '/designer',
        templateUrl: 'views/workflow/definitions.html',
        controller: 'WorkflowDefinitionsController as vm',
        data: { pageTitle: 'Workflow Definitions', module: 'workflow', feature: 'Workflow Designer' }
      });

    // ==================== REPORTS ====================
    $stateProvider
      .state('app.reports', {
        abstract: true,
        url: '/reports',
        template: '<div ui-view></div>',
        data: { permission: 'reports.view' }
      })
      .state('app.reports.catalog', {
        url: '/',
        template: '<acip-report-catalog></acip-report-catalog>',
        data: { pageTitle: 'Reports', module: 'reports', feature: 'Report Catalog', hybrid: 'angular8' }
      })
      .state('app.reports.scheduled', {
        url: '/scheduled',
        template: '<acip-scheduled-reports></acip-scheduled-reports>',
        data: { pageTitle: 'Scheduled Reports', module: 'reports', feature: 'Scheduled Reports', hybrid: 'angular8' }
      })
      .state('app.reports.viewer', {
        url: '/:reportId',
        template: '<acip-report-viewer></acip-report-viewer>',
        data: { pageTitle: 'Report Viewer', module: 'reports', feature: 'Report Viewer', hybrid: 'angular8' }
      });

    // ==================== ADMIN ====================
    $stateProvider
      .state('app.admin', {
        abstract: true,
        url: '/admin',
        template: '<div ui-view></div>',
        data: { permission: 'admin.users' }
      })
      .state('app.admin.users', {
        url: '/users',
        template: '<acip-admin-users></acip-admin-users>',
        data: { pageTitle: 'User Management', module: 'admin', feature: 'Users', hybrid: 'angular8' }
      })
      .state('app.admin.userDetail', {
        url: '/users/:userId',
        template: '<acip-admin-user-detail></acip-admin-user-detail>',
        data: { pageTitle: 'User Detail', module: 'admin', feature: 'User Detail', hybrid: 'angular8' }
      })
      .state('app.admin.roles', {
        url: '/roles',
        templateUrl: 'views/admin/directory.html',
        controller: 'AdminRolesListController as vm',
        data: { pageTitle: 'Role Management', module: 'admin', feature: 'Roles' }
      })
      .state('app.admin.featureFlags', {
        url: '/feature-flags',
        templateUrl: 'views/admin/directory.html',
        controller: 'AdminFeatureFlagsListController as vm',
        data: { pageTitle: 'Feature Flags', module: 'admin', feature: 'Feature Flags' }
      })
      .state('app.admin.permissions', {
        url: '/permissions',
        template: '<acip-admin-permissions></acip-admin-permissions>',
        data: { pageTitle: 'Permissions', module: 'admin', feature: 'Permissions', hybrid: 'angular8' }
      })
      .state('app.admin.system', {
        url: '/system',
        template: '<acip-admin-system></acip-admin-system>',
        data: { pageTitle: 'System Configuration', module: 'admin', feature: 'System Config', hybrid: 'angular8' }
      });

    // ==================== NOTIFICATIONS ====================
    $stateProvider
      .state('app.notifications', {
        abstract: true,
        url: '/notifications',
        template: '<div ui-view></div>'
      })
      .state('app.notifications.center', {
        url: '/',
        template: '<acip-notification-center></acip-notification-center>',
        data: { pageTitle: 'Notifications', module: 'notifications', feature: 'Notification Center', hybrid: 'angular8' }
      })
      .state('app.notifications.templates', {
        url: '/templates',
        template: '<acip-email-templates></acip-email-templates>',
        data: { pageTitle: 'Email Templates', module: 'notifications', feature: 'Email Templates', hybrid: 'angular8' }
      });

    // ==================== AUDIT ====================
    $stateProvider
      .state('app.audit', {
        abstract: true,
        url: '/audit',
        template: '<div ui-view></div>',
        data: { permission: 'audit.view' }
      })
      .state('app.audit.log', {
        url: '/log',
        template: '<acip-audit-log></acip-audit-log>',
        data: { pageTitle: 'Audit Log', module: 'audit', feature: 'Audit Trail', hybrid: 'angular8' }
      })
      .state('app.audit.loginHistory', {
        url: '/login-history',
        template: '<acip-login-history></acip-login-history>',
        data: { pageTitle: 'Login History', module: 'audit', feature: 'Login History', hybrid: 'angular8' }
      })
      .state('app.audit.compliance', {
        url: '/compliance',
        template: '<acip-compliance-reports></acip-compliance-reports>',
        data: { pageTitle: 'Compliance Reports', module: 'audit', feature: 'Compliance', hybrid: 'angular8' }
      });

    // ==================== SEARCH ====================
    $stateProvider
      .state('app.search', {
        abstract: true,
        url: '/search',
        template: '<div ui-view></div>'
      })
      .state('app.search.global', {
        url: '/?q&type',
        templateUrl: 'views/search/global.html',
        controller: 'GlobalSearchController as vm',
        data: { pageTitle: 'Global Search', module: 'search', feature: 'Global Search' }
      })
      .state('app.search.saved', {
        url: '/saved',
        templateUrl: 'views/search/saved.html',
        controller: 'SavedSearchesController as vm',
        data: { pageTitle: 'Saved Searches', module: 'search', feature: 'Saved Searches' }
      });

    // ==================== INTEGRATIONS ====================
    $stateProvider
      .state('app.integrations', {
        abstract: true,
        url: '/integrations',
        template: '<div ui-view></div>'
      })
      .state('app.integrations.health', {
        url: '/health',
        template: '<acip-integration-health></acip-integration-health>',
        data: { pageTitle: 'Integration Health', module: 'integrations', feature: 'Health Dashboard', hybrid: 'angular8' }
      });

    // ==================== UNIFIED WORKBENCH ====================
    $stateProvider
      .state('app.workspace', {
        abstract: true,
        url: '/workspace',
        template: '<div ui-view></div>'
      })
      .state('app.workspace.home', {
        url: '',
        templateUrl: 'views/workbench/workspace.html',
        controller: 'WorkspaceHomeController as vm',
        data: { pageTitle: 'My Workspace', module: 'workbench', feature: 'Workspace Home' }
      })
      .state('app.workbench', {
        abstract: true,
        url: '/workbench',
        template: '<div ui-view></div>'
      })
      .state('app.workbench.record', {
        url: '/:type/:id/:tab?',
        templateUrl: 'views/workbench/shell.html',
        controller: 'WorkbenchShellController as vm',
        data: { pageTitle: 'Workbench', module: 'workbench', feature: 'Unified Record View' }
      });

  }]);
