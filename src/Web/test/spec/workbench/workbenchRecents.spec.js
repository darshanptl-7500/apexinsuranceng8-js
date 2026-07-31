'use strict';

/**
 * Unified Workbench — WorkbenchRecents unit tests (Karma/Jasmine).
 */
describe('WorkbenchRecents', function () {
  var WorkbenchRecents;
  var $httpBackend;
  var $window;
  var ACIP_API;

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

  beforeEach(inject(function (_WorkbenchRecents_, _$httpBackend_, _$window_, _ACIP_API_) {
    WorkbenchRecents = _WorkbenchRecents_;
    $httpBackend = _$httpBackend_;
    $window = _$window_;
    ACIP_API = _ACIP_API_;
    $window.localStorage.removeItem('acip_workbench_recents');
  }));

  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('lists recents from API and caches locally', function () {
    $httpBackend.expectGET('/api/browse/workspace/recents?userId=7').respond(200, {
      items: [{ entityType: 'customer', entityId: 1, title: 'Acme', status: 'Active' }]
    });

    var result;
    WorkbenchRecents.list().then(function (items) { result = items; });
    $httpBackend.flush();

    expect(result.length).toBe(1);
    expect(result[0].title).toBe('Acme');
    expect(WorkbenchRecents.listSync().length).toBe(1);
  });

  it('push posts recent and updates local cache on success', function () {
    $httpBackend.expectPOST('/api/browse/workspace/recents', function (body) {
      var parsed = angular.fromJson(body);
      return parsed.entityType === 'claim' && parsed.entityId === 9 && parsed.userId === 7;
    }).respond(200, {
      items: [{ entityType: 'claim', entityId: 9, title: 'CLM-9', status: 'Open' }]
    });

    var result;
    WorkbenchRecents.push({ entityType: 'claim', entityId: 9, title: 'CLM-9', status: 'Open' })
      .then(function (items) { result = items; });
    $httpBackend.flush();

    expect(result[0].entityType).toBe('claim');
    expect(WorkbenchRecents.listSync()[0].entityId).toBe(9);
  });

  it('falls back to localStorage when list API fails', function () {
    $window.localStorage.setItem('acip_workbench_recents', angular.toJson([
      { entityType: 'policy', entityId: 3, title: 'POL-3' }
    ]));
    $httpBackend.expectGET('/api/browse/workspace/recents?userId=7').respond(500, {});

    var result;
    WorkbenchRecents.list().then(function (items) { result = items; });
    $httpBackend.flush();

    expect(result.length).toBe(1);
    expect(result[0].title).toBe('POL-3');
  });
});
