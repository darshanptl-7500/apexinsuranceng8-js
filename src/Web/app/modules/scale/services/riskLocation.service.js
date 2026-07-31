(function () {
  'use strict';
  angular.module('apexApp').service('RiskLocationService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/riskLocation', { params: p }); };
    this.get = function (id) { return $http.get('/api/riskLocation/' + id); };
  }]);
})();