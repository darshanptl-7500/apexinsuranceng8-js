'use strict';

describe('apexApp module', function () {
  var $rootScope;

  beforeEach(module('apexApp'));

  beforeEach(inject(function (_$rootScope_) {
    $rootScope = _$rootScope_;
  }));

  it('should be defined', function () {
    expect(angular.module('apexApp')).toBeDefined();
  });

  it('should expose event bus on rootScope', function () {
    expect($rootScope.$on).toBeDefined();
  });
});
