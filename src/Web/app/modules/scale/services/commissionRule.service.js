(function () {
  'use strict';
  angular.module('apexApp').service('CommissionRuleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/commissionRule', { params: p }); };
    this.get = function (id) { return $http.get('/api/commissionRule/' + id); };
  }]);
})();