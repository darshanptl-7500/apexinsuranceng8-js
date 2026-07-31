(function () {
  'use strict';
  angular.module('apexApp').service('CurrencyRateService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/currencyRate', { params: p }); };
    this.get = function (id) { return $http.get('/api/currencyRate/' + id); };
  }]);
})();