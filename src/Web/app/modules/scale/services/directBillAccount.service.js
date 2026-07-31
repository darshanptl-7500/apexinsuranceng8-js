(function () {
  'use strict';
  angular.module('apexApp').service('DirectBillAccountService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/directBillAccount', { params: p }); };
    this.get = function (id) { return $http.get('/api/directBillAccount/' + id); };
  }]);
})();