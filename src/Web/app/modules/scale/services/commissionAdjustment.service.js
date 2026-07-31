(function () {
  'use strict';
  angular.module('apexApp').service('CommissionAdjustmentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/commissionAdjustment', { params: p }); };
    this.get = function (id) { return $http.get('/api/commissionAdjustment/' + id); };
  }]);
})();