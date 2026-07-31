/**
 * Downgrade Angular 8 components/services for consumption by AngularJS ui-router.
 * Selectors use acip-* prefix to avoid colliding with legacy directives.
 */
import { downgradeComponent, downgradeInjectable } from '@angular/upgrade/static';

import { NgAuthService } from '../core/services/ng-auth.service';
import { NgSessionService } from '../core/services/ng-session.service';
import { ApiClientService } from '../core/services/api-client.service';

import { LoginComponent } from '../features/auth/components/login.component';
import { ForgotPasswordComponent } from '../features/auth/components/forgot-password.component';
import { ResetPasswordComponent } from '../features/auth/components/reset-password.component';
import { MfaComponent } from '../features/auth/components/mfa.component';
import { DashboardShellComponent } from '../features/dashboard/components/dashboard-shell.component';
import { CustomersListComponent } from '../features/customers/components/customers-list.component';
import { CustomerCreateComponent } from '../features/customers/components/customer-create.component';
import { BrokersListComponent } from '../features/brokers/components/brokers-list.component';
import { BrokerDetailComponent } from '../features/brokers/components/broker-detail.component';
import { InvoicesListComponent } from '../features/billing/components/invoices-list.component';
import { InvoiceDetailComponent } from '../features/billing/components/invoice-detail.component';
import { PaymentsListComponent } from '../features/billing/components/payments-list.component';
import { ArAgingComponent } from '../features/billing/components/ar-aging.component';
import { AdminUsersComponent } from '../features/admin/components/admin-users.component';
import { AdminUserDetailComponent } from '../features/admin/components/admin-user-detail.component';
import { AdminPermissionsComponent } from '../features/admin/components/admin-permissions.component';
import { AdminSystemComponent } from '../features/admin/components/admin-system.component';
import { AuditListComponent } from '../features/audit/components/audit-list.component';
import { LoginHistoryComponent } from '../features/audit/components/login-history.component';
import { ComplianceComponent } from '../features/audit/components/compliance.component';
import { GlobalSearchComponent } from '../features/search/components/global-search.component';
import { SavedSearchesComponent } from '../features/search/components/saved-searches.component';
import { NotificationCenterComponent } from '../features/notifications/components/notification-center.component';
import { EmailTemplatesComponent } from '../features/notifications/components/email-templates.component';
import { ReportCatalogComponent } from '../features/reports/components/report-catalog.component';
import { ScheduledReportsComponent } from '../features/reports/components/scheduled-reports.component';
import { ReportViewerComponent } from '../features/reports/components/report-viewer.component';
import { DocumentsListComponent } from '../features/documents/components/documents-list.component';
import { DocumentUploadComponent } from '../features/documents/components/document-upload.component';
import { DocumentDetailComponent } from '../features/documents/components/document-detail.component';
import { OcrQueueComponent } from '../features/documents/components/ocr-queue.component';
import { IntegrationHealthComponent } from '../features/integrations/components/integration-health.component';

declare const angular: any;

export function registerDowngradedProviders(): void {
  const app = angular.module('apexApp');

  // Downgraded Angular services available to AngularJS DI
  app.factory('NgAuthService', downgradeInjectable(NgAuthService));
  app.factory('NgSessionService', downgradeInjectable(NgSessionService));
  app.factory('ApiClientService', downgradeInjectable(ApiClientService));

  // Auth
  app.directive('acipLogin', downgradeComponent({ component: LoginComponent }) as any);
  app.directive('acipForgotPassword', downgradeComponent({ component: ForgotPasswordComponent }) as any);
  app.directive('acipResetPassword', downgradeComponent({ component: ResetPasswordComponent }) as any);
  app.directive('acipMfa', downgradeComponent({ component: MfaComponent }) as any);

  // Dashboard
  app.directive('acipDashboardShell', downgradeComponent({
    component: DashboardShellComponent,
    inputs: ['dashboardType']
  }) as any);

  // Customers / Brokers / Billing
  app.directive('acipCustomersList', downgradeComponent({ component: CustomersListComponent }) as any);
  app.directive('acipCustomerCreate', downgradeComponent({ component: CustomerCreateComponent }) as any);
  app.directive('acipBrokersList', downgradeComponent({ component: BrokersListComponent }) as any);
  app.directive('acipBrokerDetail', downgradeComponent({ component: BrokerDetailComponent }) as any);
  app.directive('acipInvoicesList', downgradeComponent({ component: InvoicesListComponent }) as any);
  app.directive('acipInvoiceDetail', downgradeComponent({ component: InvoiceDetailComponent }) as any);
  app.directive('acipPaymentsList', downgradeComponent({ component: PaymentsListComponent }) as any);
  app.directive('acipArAging', downgradeComponent({ component: ArAgingComponent }) as any);

  // Admin / Audit / Search / Notifications / Reports / Documents / Integrations
  app.directive('acipAdminUsers', downgradeComponent({ component: AdminUsersComponent }) as any);
  app.directive('acipAdminUserDetail', downgradeComponent({ component: AdminUserDetailComponent }) as any);
  app.directive('acipAdminPermissions', downgradeComponent({ component: AdminPermissionsComponent }) as any);
  app.directive('acipAdminSystem', downgradeComponent({ component: AdminSystemComponent }) as any);
  app.directive('acipAuditLog', downgradeComponent({ component: AuditListComponent }) as any);
  app.directive('acipLoginHistory', downgradeComponent({ component: LoginHistoryComponent }) as any);
  app.directive('acipComplianceReports', downgradeComponent({ component: ComplianceComponent }) as any);
  app.directive('acipGlobalSearch', downgradeComponent({ component: GlobalSearchComponent }) as any);
  app.directive('acipSavedSearches', downgradeComponent({ component: SavedSearchesComponent }) as any);
  app.directive('acipNotificationCenter', downgradeComponent({ component: NotificationCenterComponent }) as any);
  app.directive('acipEmailTemplates', downgradeComponent({ component: EmailTemplatesComponent }) as any);
  app.directive('acipReportCatalog', downgradeComponent({ component: ReportCatalogComponent }) as any);
  app.directive('acipScheduledReports', downgradeComponent({ component: ScheduledReportsComponent }) as any);
  app.directive('acipReportViewer', downgradeComponent({ component: ReportViewerComponent }) as any);
  app.directive('acipDocumentsList', downgradeComponent({ component: DocumentsListComponent }) as any);
  app.directive('acipDocumentUpload', downgradeComponent({ component: DocumentUploadComponent }) as any);
  app.directive('acipDocumentDetail', downgradeComponent({ component: DocumentDetailComponent }) as any);
  app.directive('acipOcrQueue', downgradeComponent({ component: OcrQueueComponent }) as any);
  app.directive('acipIntegrationHealth', downgradeComponent({ component: IntegrationHealthComponent }) as any);
}
