import {Inject, DoBootstrap, NgModule} from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { HttpClientModule } from '@angular/common/http';
import { UpgradeModule, setAngularJSGlobal } from '@angular/upgrade/static';

import { CoreModule } from './core/core.module';
import { UiRouterBridge } from './core/services/ui-router-bridge.service';

import { AuthFeatureModule } from './features/auth/auth.module';
import { DashboardFeatureModule } from './features/dashboard/dashboard.module';
import { CustomersFeatureModule } from './features/customers/customers.module';
import { BrokersFeatureModule } from './features/brokers/brokers.module';
import { BillingFeatureModule } from './features/billing/billing.module';
import { AdminFeatureModule } from './features/admin/admin.module';
import { AuditFeatureModule } from './features/audit/audit.module';
import { SearchFeatureModule } from './features/search/search.module';
import { NotificationsFeatureModule } from './features/notifications/notifications.module';
import { ReportsFeatureModule } from './features/reports/reports.module';
import { DocumentsFeatureModule } from './features/documents/documents.module';
import { IntegrationsFeatureModule } from './features/integrations/integrations.module';

import { registerDowngradedProviders } from './hybrid/ng-downgrades';

declare const angular: any;

/**
 * Hybrid AppModule — Angular owns bootstrap; AngularJS apexApp is upgraded in place.
 * Migrated screens are downgraded components hosted by ui-router templates.
 */
@NgModule({
  imports: [
    BrowserModule,
    HttpClientModule,
    UpgradeModule,
    CoreModule,
    AuthFeatureModule,
    DashboardFeatureModule,
    CustomersFeatureModule,
    BrokersFeatureModule,
    BillingFeatureModule,
    AdminFeatureModule,
    AuditFeatureModule,
    SearchFeatureModule,
    NotificationsFeatureModule,
    ReportsFeatureModule,
    DocumentsFeatureModule,
    IntegrationsFeatureModule
  ]
})
export class AppModule implements DoBootstrap {
  constructor(
    @Inject(UpgradeModule) private upgrade: UpgradeModule,
    @Inject(UiRouterBridge) private bridge: UiRouterBridge
  ) {}

  ngDoBootstrap(): void {
    setAngularJSGlobal(angular);
    registerDowngradedProviders();

    this.upgrade.bootstrap(document.body, ['apexApp'], { strictDi: false });

    try {
      const $injector = angular.element(document.body).injector();
      this.bridge.attach($injector.get('$state'));
    } catch (e) {
      console.warn('[AppModule] Unable to attach ui-router bridge', e);
    }
  }
}
