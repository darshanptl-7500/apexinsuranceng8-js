(function () {
  'use strict';
  angular.module('apexApp').service('RateTableService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/rateTable', { params: p }); };
    this.get = function (id) { return $http.get('/api/rateTable/' + id); };
  }]);
})();