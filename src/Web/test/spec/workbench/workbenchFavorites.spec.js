'use strict';

/**
 * Unified Workbench — WorkbenchFavorites unit tests (Karma/Jasmine).
 */
describe('WorkbenchFavorites', function () {
  var WorkbenchFavorites;
  var $httpBackend;
  var $window;

  beforeEach(module('apexApp.workbench', function ($provide) {
    $provide.value('ACIP_API', { BASE_URL: '/api' });
    $provide.value('SessionService', {
      getUser: function () { return { userId: 7 }; }
    });
    $provide.factory('ApiService', function ($http) {
      return {
        get: function (url, config) {
          return $http.get(url, config).then(function (r) { return r.data; });
        },
        post: function (url, body, config) {
          return $http.post(url, body, config).then(function (r) { return r.data; });
        },
        delete: function (url, config) {
          return $http.delete(url, config).then(function (r) { return r.data; });
        }
      };
    });
  }));

  beforeEach(inject(function (_WorkbenchFavorites_, _$httpBackend_, _$window_) {
    WorkbenchFavorites = _WorkbenchFavorites_;
    $httpBackend = _$httpBackend_;
    $window = _$window_;
    $window.localStorage.removeItem('acip_workbench_favorites');
  }));

  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('add posts favorite and caches list', function () {
    $httpBackend.expectPOST('/api/browse/workspace/favorites').respond(200, {
      items: [{ entityType: 'customer', entityId: 1, title: 'Acme' }]
    });

    var result;
    WorkbenchFavorites.add({ entityType: 'customer', entityId: 1, title: 'Acme' })
      .then(function (items) { result = items; });
    $httpBackend.flush();

    expect(result.length).toBe(1);
    expect(WorkbenchFavorites.listSync()[0].title).toBe('Acme');
  });

  it('remove deletes favorite', function () {
    $httpBackend.expectDELETE('/api/browse/workspace/favorites/customer/1?userId=7').respond(200, {
      items: []
    });

    var result;
    WorkbenchFavorites.remove('customer', 1).then(function (items) { result = items; });
    $httpBackend.flush();

    expect(result.length).toBe(0);
  });

  it('isFavorite uses check endpoint when not in local cache', function () {
    $httpBackend.expectGET('/api/browse/workspace/favorites/check/claim/5?userId=7').respond(200, {
      isFavorite: true
    });

    var flag;
    WorkbenchFavorites.isFavorite('claim', 5).then(function (v) { flag = v; });
    $httpBackend.flush();

    expect(flag).toBe(true);
  });
});
