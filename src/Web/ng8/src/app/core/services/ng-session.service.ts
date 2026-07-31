import { Injectable } from '@angular/core';
import { ACIP_SESSION } from '../constants';
import { SessionUser } from '../models/session-user.model';

/**
 * Angular-native session facade.
 * Reads/writes the same cookie + localStorage keys as AngularJS SessionService
 * so hybrid auth state stays in sync across frameworks.
 */
@Injectable({ providedIn: 'root' })
export class NgSessionService {
  save(token: string, user: SessionUser, refreshToken?: string): void {
    this.setCookie(ACIP_SESSION.TOKEN_KEY, token);
    this.setCookie(ACIP_SESSION.USER_KEY, JSON.stringify(user));
    if (refreshToken) {
      this.setCookie(ACIP_SESSION.REFRESH_KEY, refreshToken);
    }
    try {
      localStorage.setItem(ACIP_SESSION.TOKEN_KEY, token);
    } catch (e) { /* IE private mode */ }
  }

  restore(): { token: string; user: SessionUser } | null {
    let token = this.getCookie(ACIP_SESSION.TOKEN_KEY);
    const userRaw = this.getCookie(ACIP_SESSION.USER_KEY);
    if (!token) {
      try { token = localStorage.getItem(ACIP_SESSION.TOKEN_KEY); } catch (e) { /* ignore */ }
    }
    if (token && userRaw) {
      try {
        return { token, user: JSON.parse(userRaw) };
      } catch (e) {
        return null;
      }
    }
    return null;
  }

  clear(): void {
    this.deleteCookie(ACIP_SESSION.TOKEN_KEY);
    this.deleteCookie(ACIP_SESSION.USER_KEY);
    this.deleteCookie(ACIP_SESSION.REFRESH_KEY);
    try { localStorage.removeItem(ACIP_SESSION.TOKEN_KEY); } catch (e) { /* ignore */ }
  }

  getToken(): string | null {
    return this.getCookie(ACIP_SESSION.TOKEN_KEY) ||
      (typeof localStorage !== 'undefined' ? localStorage.getItem(ACIP_SESSION.TOKEN_KEY) : null);
  }

  getUser(): SessionUser | null {
    const raw = this.getCookie(ACIP_SESSION.USER_KEY);
    if (!raw) { return null; }
    try { return JSON.parse(raw); } catch (e) { return null; }
  }

  private getCookie(name: string): string | null {
    const match = document.cookie.match(new RegExp('(?:^|; )' + name.replace(/([.$?*|{}()[\]\\/+^])/g, '\\$1') + '=([^;]*)'));
    return match ? decodeURIComponent(match[1]) : null;
  }

  private setCookie(name: string, value: string): void {
    document.cookie = name + '=' + encodeURIComponent(value) + ';path=/';
  }

  private deleteCookie(name: string): void {
    document.cookie = name + '=;path=/;expires=Thu, 01 Jan 1970 00:00:00 GMT';
  }
}
