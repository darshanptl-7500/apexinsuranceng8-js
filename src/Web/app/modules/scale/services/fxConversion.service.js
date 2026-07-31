(function () {
  'use strict';
  angular.module('apexApp').service('FxConversionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/fxConversion', { params: p }); };
    this.get = function (id) { return $http.get('/api/fxConversion/' + id); };
  }]);
})();