(function () {
  'use strict';
  angular.module('apexApp').service('BusinessInterruptionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/businessInterruption', { params: p }); };
    this.get = function (id) { return $http.get('/api/businessInterruption/' + id); };
  }]);
})();