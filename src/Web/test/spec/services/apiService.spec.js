'use strict';

describe('ApiService', function () {
  var $httpBackend, ApiService, ACIP_EVENTS, $rootScope;

  beforeEach(module('apexApp'));

  beforeEach(inject(function ($injector) {
    $httpBackend = $injector.get('$httpBackend');
    ApiService = $injector.get('ApiService');
    ACIP_EVENTS = $injector.get('ACIP_EVENTS');
    $rootScope = $injector.get('$rootScope');
  }));

  afterEach(function () {
    try {
      $httpBackend.flush();
    } catch (e) { /* no pending */ }
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('get returns response data and broadcasts loading events', function () {
    var loading = 0;
    $rootScope.$on(ACIP_EVENTS.LOADING_START, function () { loading++; });
    $rootScope.$on(ACIP_EVENTS.LOADING_END, function () { loading++; });

    $httpBackend.expectGET('http://localhost:56123/api/customers').respond(200, { id: 1 });

    var result;
    ApiService.get('http://localhost:56123/api/customers').then(function (data) {
      result = data;
    });
    $httpBackend.flush();

    expect(result).toEqual({ id: 1 });
    expect(loading).toBe(2);
  });

  it('buildUrl appends query params', function () {
    var url = ApiService.buildUrl('/policies', { page: 1, q: 'acme' });
    expect(url).toContain('/policies?');
    expect(url).toContain('page=1');
    expect(url).toContain('q=acme');
  });

  it('post rejects with normalized error message', function () {
    $httpBackend.expectPOST('http://localhost:56123/api/auth/login', { user: 'a' })
      .respond(401, { message: 'Invalid credentials', code: 'AUTH' });

    var err;
    ApiService.post('http://localhost:56123/api/auth/login', { user: 'a' }).catch(function (e) {
      err = e;
    });
    $httpBackend.flush();

    expect(err.status).toBe(401);
    expect(err.message).toBe('Invalid credentials');
    expect(err.code).toBe('AUTH');
  });
});
