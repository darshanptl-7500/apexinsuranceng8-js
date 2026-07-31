(function () {
  'use strict';
  angular.module('apexApp').service('PaymentPortalSessionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/paymentPortalSession', { params: p }); };
    this.get = function (id) { return $http.get('/api/paymentPortalSession/' + id); };
  }]);
})();