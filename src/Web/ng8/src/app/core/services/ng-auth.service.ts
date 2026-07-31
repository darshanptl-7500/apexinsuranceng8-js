import {Inject, Injectable} from '@angular/core';
import { Observable } from 'rxjs';
import { map, tap } from 'rxjs/operators';
import { ApiClientService } from './api-client.service';
import { NgSessionService } from './ng-session.service';
import { AuthLoginResponse, SessionUser } from '../models/session-user.model';

const ROLE_HOME: { role: string; state: string }[] = [
  { role: 'ADMIN', state: 'app.dashboard.executive' },
  { role: 'UNDERWRITER', state: 'app.dashboard.underwriter' },
  { role: 'ADJUSTER', state: 'app.dashboard.claims' },
  { role: 'BROKER_USER', state: 'app.dashboard.broker' },
  { role: 'BILLING', state: 'app.billing.invoices' },
  { role: 'CSR', state: 'app.dashboard.workQueue' },
  { role: 'READONLY', state: 'app.dashboard.executive' }
];

/**
 * Angular auth service — same login/MFA/home-state contracts as AngularJS AuthService.
 * Downgraded for AngularJS consumers during hybrid coexistence.
 */
@Injectable({ providedIn: 'root' })
export class NgAuthService {
  constructor(
    @Inject(ApiClientService) private api: ApiClientService,
    @Inject(NgSessionService) private session: NgSessionService
  ) {}

  login(credentials: {
    username?: string;
    password?: string;
    rememberMe?: boolean;
    domain?: string;
  }): Observable<AuthLoginResponse> {
    const payload = {
      UserName: credentials.username,
      Password: credentials.password,
      RememberMe: credentials.rememberMe,
      Domain: credentials.domain || 'APEX'
    };
    return this.api.post<AuthLoginResponse>('/api/auth/login', payload).pipe(
      tap(response => {
        if (!response.requiresMfa) {
          this.persist(response);
        }
      })
    );
  }

  completeMfaLogin(challengeId: string, code: string): Observable<AuthLoginResponse> {
    // Mirror AngularJS AuthService.verifyMfa contract
    return this.api.post<AuthLoginResponse>('/api/auth/mfa/verify', {
      Code: code,
      ChallengeId: challengeId
    }).pipe(
      tap(response => this.persist(response))
    );
  }

  forgotPassword(email: string): Observable<any> {
    return this.api.post('/api/auth/password-reset/request', {
      Identifier: email,
      DeliveryMethod: 'Email'
    });
  }

  resetPassword(token: string, password: string): Observable<any> {
    return this.api.post('/api/auth/password-reset/confirm', {
      Token: token,
      Password: password,
      ConfirmPassword: password
    });
  }

  logout(): void {
    this.session.clear();
  }

  isAuthenticated(): boolean {
    return !!this.session.getToken();
  }

  getHomeState(response?: AuthLoginResponse): string {
    if (response && response.homeState) { return response.homeState; }
    const user = this.session.getUser();
    const roles = (response && response.roles) || (user && user.roles) || [];
    for (let i = 0; i < ROLE_HOME.length; i++) {
      if (roles.indexOf(ROLE_HOME[i].role) > -1) {
        return ROLE_HOME[i].state;
      }
    }
    return 'app.dashboard.executive';
  }

  hasPermission(permission: string): boolean {
    const user = this.session.getUser();
    const perms = (user && user.permissions) || [];
    return perms.indexOf(permission) > -1 || perms.indexOf('*') > -1;
  }

  private persist(response: AuthLoginResponse): void {
    const user: SessionUser = {
      userId: response.userId,
      userName: response.userName,
      email: response.email || response.userName,
      displayName: response.displayName || response.userName,
      roles: response.roles || [],
      permissions: response.permissions || [],
      homeState: response.homeState || undefined
    };
    this.session.save(response.token, user, response.refreshToken);
  }
}
