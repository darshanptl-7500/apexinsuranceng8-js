'use strict';

describe('AuthService', function () {
  var AuthService, SessionService;

  beforeEach(module('apexApp'));

  beforeEach(inject(function ($injector) {
    AuthService = $injector.get('AuthService');
    SessionService = $injector.get('SessionService');
    SessionService.clear();
  }));

  afterEach(function () {
    SessionService.clear();
  });

  it('hasRole is case-insensitive against session user roles', function () {
    SessionService.save('t', { roles: ['Underwriter', 'admin'] });
    expect(AuthService.hasRole('ADMIN')).toBe(true);
    expect(AuthService.hasRole('underwriter')).toBe(true);
    expect(AuthService.hasRole('CLAIMS')).toBe(false);
  });

  it('hasPermission grants all for ADMIN and matches listed permissions', function () {
    SessionService.save('t', { roles: ['ADMIN'], permissions: [] });
    expect(AuthService.hasPermission('anything')).toBe(true);

    SessionService.save('t', { roles: ['UW'], permissions: ['policies.view'] });
    expect(AuthService.hasPermission('policies.view')).toBe(true);
    expect(AuthService.hasPermission('admin.users')).toBe(false);
    expect(AuthService.hasPermission('')).toBe(true);
  });

  it('getHomeState prefers loginResponse.homeState then role map', function () {
    expect(AuthService.getHomeState({ homeState: 'app.custom' })).toBe('app.custom');
    expect(AuthService.getHomeState({ roles: ['UNDERWRITER'] })).toBe('app.dashboard.underwriter');
  });
});
