(function () {
  'use strict';
  angular.module('apexApp').service('PolicyConditionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyCondition', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyCondition/' + id); };
  }]);
})();