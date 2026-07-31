import { Injectable } from '@angular/core';

/**
 * Thin bridge to AngularJS ui-router $state from Angular components.
 * Injected via UpgradeModule / $injector after hybrid bootstrap.
 */
@Injectable({ providedIn: 'root' })
export class UiRouterBridge {
  private state: any;

  /** Called once from AppModule constructor after UpgradeModule is ready. */
  attach($state: any): void {
    this.state = $state;
  }

  go(to: string, params?: any, options?: any): void {
    if (!this.state) {
      console.warn('[UiRouterBridge] $state not attached yet:', to);
      return;
    }
    this.state.go(to, params, options);
  }

  currentName(): string {
    return (this.state && this.state.current && this.state.current.name) || '';
  }

  params(): any {
    return (this.state && this.state.params) || {};
  }
}
