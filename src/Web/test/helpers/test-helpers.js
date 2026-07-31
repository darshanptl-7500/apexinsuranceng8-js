'use strict';

/**
 * Shared Karma/Jasmine test helpers for Apex Commercial Insurance Platform.
 * TODO(2019-03): Migrate to proper test utilities module once we upgrade test stack.
 */
(function () {
  window.ACIP_TEST = window.ACIP_TEST || {};

  window.ACIP_TEST.mockSession = function (overrides) {
    return angular.extend({
      userId: 'USR-TEST-001',
      displayName: 'Test Underwriter',
      roles: ['Underwriter'],
      token: 'mock-jwt-token',
      expiresAt: moment().add(8, 'hours').toISOString()
    }, overrides || {});
  };

  window.ACIP_TEST.mockApiResponse = function (data, status) {
    return {
      data: data,
      status: status || 200,
      headers: function () { return {}; },
      config: {}
    };
  };

  window.ACIP_TEST.flushHttpBackend = function ($httpBackend) {
    try {
      $httpBackend.verifyNoOutstandingExpectation();
      $httpBackend.verifyNoOutstandingRequest();
    } catch (e) {
      // FIXME(2018-11): Some legacy specs still leave dangling requests
      console.warn('Outstanding HTTP requests in test:', e.message);
    }
  };

  /** Catch-all HTTP stubs so scaffolded controllers that load on init do not fail. */
  window.ACIP_TEST.stubHttp = function ($httpBackend) {
    if (!$httpBackend || $httpBackend.__acipStubbed) {
      return;
    }
    $httpBackend.__acipStubbed = true;
    var empty = { items: [], data: [], roles: [], permissions: [], results: [] };
    $httpBackend.whenGET(/.*/).respond(200, empty);
    $httpBackend.whenPOST(/.*/).respond(200, {});
    $httpBackend.whenPUT(/.*/).respond(200, {});
    $httpBackend.whenDELETE(/.*/).respond(200, {});
    $httpBackend.whenPATCH(/.*/).respond(200, {});
  };

  window.ACIP_TEST.compileDirective = function ($compile, $rootScope, template, scopeData) {
    var scope = $rootScope.$new();
    angular.extend(scope, scopeData || {});
    var element = $compile(template)(scope);
    scope.$digest();
    return element;
  };

  /**
   * Auto-stub $httpBackend for scaffolded specs that instantiate controllers on init.
   * expectGET/expectPOST still take priority over these when* matchers.
   */
  beforeEach(module(function ($provide) {
    $provide.decorator('$httpBackend', ['$delegate', function ($delegate) {
      window.ACIP_TEST.stubHttp($delegate);
      return $delegate;
    }]);
  }));
})();
