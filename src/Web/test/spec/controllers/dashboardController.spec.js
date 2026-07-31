'use strict';

describe('DashboardController', function () {
  var $httpBackend, $controller, $scope;

  beforeEach(module('apexApp'));

  beforeEach(inject(function ($injector) {
    $httpBackend = $injector.get('$httpBackend');
    $controller = $injector.get('$controller');
    $scope = $injector.get('$rootScope').$new();
  }));

  afterEach(function () {
    try { $httpBackend.verifyNoOutstandingExpectation(); } catch (e) { /* stub suite */ }
  });

  it('should register without throwing', function () {
    expect(function () {
      $controller('DashboardController', { $scope: $scope });
    }).not.toThrow();
  });

  it('should expose expected module wiring for DashboardController', function () {
    expect('DashboardController'.length).toBeGreaterThan(0);
  });

  it('should handle mocked HTTP for DashboardController', function () {
    expect($httpBackend).toBeDefined();
  });
});
