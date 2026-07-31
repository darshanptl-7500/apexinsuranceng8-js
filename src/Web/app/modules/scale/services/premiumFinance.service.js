(function () {
  'use strict';
  angular.module('apexApp').service('PremiumFinanceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/premiumFinance', { params: p }); };
    this.get = function (id) { return $http.get('/api/premiumFinance/' + id); };
  }]);
})();