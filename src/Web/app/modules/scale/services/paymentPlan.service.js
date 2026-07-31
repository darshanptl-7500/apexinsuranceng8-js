(function () {
  'use strict';
  angular.module('apexApp').service('PaymentPlanService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/paymentPlan', { params: p }); };
    this.get = function (id) { return $http.get('/api/paymentPlan/' + id); };
  }]);
})();