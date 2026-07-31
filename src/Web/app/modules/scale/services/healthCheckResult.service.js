(function () {
  'use strict';
  angular.module('apexApp').service('HealthCheckResultService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/healthCheckResult', { params: p }); };
    this.get = function (id) { return $http.get('/api/healthCheckResult/' + id); };
  }]);
})();