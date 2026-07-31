/**
 * ACIP hybrid shim — AngularJS stand-in for scripts/ng8/main.js.
 *
 * Purpose:
 *  - Keep `grunt serve` runnable before `npm run build:ng8` produces the real
 *    Angular 8 UpgradeModule bundle.
 *  - Register the same <acip-*> selectors that ui-router hybrid states expect,
 *    wired to legacy controllers/templates so behavior is preserved.
 *
 * When webpack builds the Angular 8 tranche, this file is overwritten by the
 * real JIT bundle (which calls UpgradeModule.bootstrap and sets ACIP_NG8_BOOTED).
 */
(function (window, angular) {
  'use strict';

  if (window.ACIP_NG8_BOOTED) {
    return;
  }

  var app = angular.module('apexApp');

  function shimDirective(templateUrl, controller, controllerAs) {
    return function () {
      return {
        restrict: 'E',
        scope: true,
        templateUrl: templateUrl,
        controller: controller,
        controllerAs: controllerAs || undefined,
        bindToController: !!controllerAs
      };
    };
  }

  function shimInline(template, controller, controllerAs) {
    return function () {
      return {
        restrict: 'E',
        scope: true,
        template: template,
        controller: controller,
        controllerAs: controllerAs || undefined,
        bindToController: !!controllerAs
      };
    };
  }

  // Auth
  app.directive('acipLogin', shimDirective('views/auth/login.html', 'LoginController'));
  app.directive('acipForgotPassword', shimDirective('views/auth/forgotPassword.html', 'ForgotPasswordController'));
  app.directive('acipResetPassword', shimDirective('views/auth/resetPassword.html', 'ResetPasswordController'));
  app.directive('acipMfa', shimDirective('app/modules/auth/views/mfa.html', 'AuthMfaController'));

  // Dashboard — type input mirrored onto a child that uses DashboardController
  app.directive('acipDashboardShell', function () {
    return {
      restrict: 'E',
      scope: { dashboardType: '<' },
      templateUrl: function ($element, $attrs) {
        var raw = ($attrs.dashboardType || "'executive'").replace(/'/g, '').trim();
        var map = {
          executive: 'views/dashboard/executive.html',
          underwriter: 'views/dashboard/underwriter.html',
          claims: 'views/dashboard/claims.html',
          broker: 'views/dashboard/broker.html',
          workQueue: 'views/dashboard/workQueue.html'
        };
        return map[raw] || map.executive;
      },
      controller: 'DashboardController',
      controllerAs: 'dashboard',
      bindToController: true
    };
  });

  // Customers / Brokers / Billing
  app.directive('acipCustomersList', shimDirective('views/customers/list.html', 'CustomersListController', 'vm'));
  app.directive('acipCustomerCreate', shimDirective('views/customers/create.html', 'CustomerCreateController', 'vm'));
  app.directive('acipBrokersList', shimDirective('views/brokers/list.html', 'BrokersListController', 'vm'));
  app.directive('acipBrokerDetail', shimDirective('views/brokers/detail.html', 'BrokerDetailController', 'vm'));
  app.directive('acipInvoicesList', shimDirective('views/billing/invoices.html', 'InvoicesListController', 'vm'));
  app.directive('acipInvoiceDetail', shimDirective('views/billing/invoiceDetail.html', 'InvoiceDetailController', 'vm'));
  app.directive('acipPaymentsList', shimDirective('views/billing/payments.html', 'PaymentsListController', 'vm'));
  app.directive('acipArAging', shimDirective('views/billing/aging.html', 'ArAgingController', 'vm'));

  // Admin / Audit / Search / Notifications / Reports / Documents / Integrations
  app.directive('acipAdminUsers', shimDirective('views/admin/users.html', 'AdminUsersListController', 'vm'));
  app.directive('acipAdminUserDetail', shimDirective('views/admin/userDetail.html', 'AdminUserDetailController', 'vm'));
  app.directive('acipAdminPermissions', shimDirective('views/admin/permissions.html', 'AdminPermissionsMatrixController', 'vm'));
  app.directive('acipAdminSystem', shimDirective('views/admin/system.html', 'SystemConfigController', 'vm'));
  app.directive('acipAuditLog', shimDirective('views/audit/log.html', 'AuditLogListController', 'vm'));
  app.directive('acipLoginHistory', shimDirective('views/audit/loginHistory.html', 'LoginHistoryListController', 'vm'));
  app.directive('acipComplianceReports', shimDirective('views/audit/compliance.html', 'ComplianceReportsController', 'vm'));
  app.directive('acipGlobalSearch', shimDirective('views/search/global.html', 'GlobalSearchController', 'vm'));
  app.directive('acipSavedSearches', shimDirective('views/search/saved.html', 'SavedSearchesController', 'vm'));
  app.directive('acipNotificationCenter', shimDirective('views/notifications/center.html', 'NotificationCenterController', 'vm'));
  app.directive('acipEmailTemplates', shimDirective('views/notifications/templates.html', 'EmailTemplatesController', 'vm'));
  app.directive('acipReportCatalog', shimDirective('views/reports/catalog.html', 'ReportsCatalogListController', 'vm'));
  app.directive('acipScheduledReports', shimDirective('views/reports/scheduled.html', 'ScheduledReportsController', 'vm'));
  app.directive('acipReportViewer', shimDirective('views/reports/viewer.html', 'ReportViewerController', 'vm'));
  app.directive('acipDocumentsList', shimDirective('views/documents/list.html', 'DocumentsListController', 'vm'));
  app.directive('acipDocumentUpload', shimDirective('views/documents/upload.html', 'DocumentUploadController', 'vm'));
  app.directive('acipDocumentDetail', shimDirective('views/documents/detail.html', 'DocumentDetailController', 'vm'));
  app.directive('acipOcrQueue', shimDirective('views/documents/ocr-queue.html', 'DocumentsOcrQueueBrowseController', 'vm'));
  app.directive('acipIntegrationHealth', shimDirective('app/modules/integrations/views/health.html', 'IntegrationsHealthController'));

  window.ACIP_NG8_SHIM = true;

  angular.element(document).ready(function () {
    if (window.ACIP_NG8_BOOTED) {
      return;
    }
    try {
      angular.bootstrap(document.body, ['apexApp'], { strictDi: false });
      console.info('[ACIP] Hybrid shim active (AngularJS selectors). Build ng8 for real Angular 8 components.');
    } catch (e) {
      // Already bootstrapped
      if (!(e && String(e.message || e).indexOf('btstrpd') > -1)) {
        console.error('[ACIP] Shim bootstrap failed', e);
      }
    }
  });
})(window, window.angular);
