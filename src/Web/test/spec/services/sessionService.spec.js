'use strict';

describe('SessionService', function () {
  var SessionService, $cookies, ACIP_SESSION;

  beforeEach(module('apexApp'));

  beforeEach(inject(function ($injector) {
    SessionService = $injector.get('SessionService');
    $cookies = $injector.get('$cookies');
    ACIP_SESSION = $injector.get('ACIP_SESSION');
    SessionService.clear();
  }));

  afterEach(function () {
    SessionService.clear();
  });

  it('save and restore round-trip token and user', function () {
    var user = { userId: 'U1', displayName: 'Pat', roles: ['ADMIN'] };
    SessionService.save('tok-1', user, 'refresh-1');

    expect(SessionService.getToken()).toBe('tok-1');
    expect(SessionService.getRefreshToken()).toBe('refresh-1');
    expect(SessionService.getUser().displayName).toBe('Pat');

    var restored = SessionService.restore();
    expect(restored.token).toBe('tok-1');
    expect(restored.user.userId).toBe('U1');
  });

  it('clear removes session cookies', function () {
    SessionService.save('tok-2', { userId: 'U2' }, 'r2');
    SessionService.clear();
    expect(SessionService.getToken()).toBeUndefined();
    expect(SessionService.getUser()).toBeUndefined();
    expect($cookies.get(ACIP_SESSION.TOKEN_KEY)).toBeUndefined();
  });
});
