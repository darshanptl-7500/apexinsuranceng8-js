(function () {
  'use strict';
  angular.module('apexApp').service('WageStatementService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/wageStatement', { params: p }); };
    this.get = function (id) { return $http.get('/api/wageStatement/' + id); };
  }]);
})();