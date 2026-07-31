(function () {
  'use strict';
  angular.module('apexApp').service('FinanceChargeService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/financeCharge', { params: p }); };
    this.get = function (id) { return $http.get('/api/financeCharge/' + id); };
  }]);
})();