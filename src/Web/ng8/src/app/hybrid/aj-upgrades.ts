/**
 * Upgrade selected AngularJS services for optional injection into Angular.
 * Migrated features prefer HttpClient-based ApiClientService; these bridges
 * keep coexistence realistic for shell / guard code that still lives in AJ.
 */
import { InjectionToken } from '@angular/core';

export const AJ_API_SERVICE = new InjectionToken<any>('ApiService');
export const AJ_AUTH_SERVICE = new InjectionToken<any>('AuthService');
export const AJ_SESSION_SERVICE = new InjectionToken<any>('SessionService');
export const AJ_STATE = new InjectionToken<any>('$state');

export function ajApiServiceFactory(i: any): any {
  return i.get('ApiService');
}

export function ajAuthServiceFactory(i: any): any {
  return i.get('AuthService');
}

export function ajSessionServiceFactory(i: any): any {
  return i.get('SessionService');
}

export function ajStateFactory(i: any): any {
  return i.get('$state');
}
