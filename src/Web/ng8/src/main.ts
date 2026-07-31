/**
 * ACIP Angular 8 + AngularJS hybrid entry.
 * Host page must load AngularJS (apexApp) scripts before this bundle.
 */
import './polyfills';
import '@angular/compiler';

import { enableProdMode, NgModuleRef } from '@angular/core';
import { platformBrowserDynamic } from '@angular/platform-browser-dynamic';
import { AppModule } from './app/app.module';
import { environment } from './environments/environment';

if (environment.production) {
  enableProdMode();
}

function markBooted(): void {
  (window as any).ACIP_NG8_BOOTED = true;
  (window as any).ACIP_NG8_SHIM = false;
  console.info('[ACIP] Angular 8 + AngularJS hybrid bootstrap OK');
}

function alreadyBootstrapped(angular: any): boolean {
  try {
    return !!angular.element(document.body).injector();
  } catch (e) {
    return false;
  }
}

function fallbackToAngularJS(reason: any): void {
  console.error('[ACIP hybrid bootstrap failed]', reason);
  (window as any).ACIP_NG8_BOOTED = false;

  const angular = (window as any).angular;
  if (!angular) {
    return;
  }

  try {
    if (!alreadyBootstrapped(angular)) {
      angular.bootstrap(document.body, ['apexApp'], { strictDi: false });
      (window as any).ACIP_AJ_ONLY = true;
      console.warn('[ACIP] Fell back to AngularJS-only bootstrap after hybrid failure.');
    }
  } catch (e) {
    console.error('[ACIP] AngularJS fallback also failed', e);
  }
}

function startHybrid(): void {
  const angular = (window as any).angular;
  if (!angular) {
    fallbackToAngularJS(new Error('AngularJS global `angular` not found on window'));
    return;
  }
  if (!angular.module) {
    fallbackToAngularJS(new Error('AngularJS not fully loaded'));
    return;
  }

  platformBrowserDynamic()
    .bootstrapModule(AppModule)
    .then(function (_ref: NgModuleRef<AppModule>) {
      markBooted();
    })
    .catch(fallbackToAngularJS);
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', startHybrid);
} else {
  startHybrid();
}
