(function () {
  'use strict';
  angular.module('apexApp').service('PolicyFormEditionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyFormEdition', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyFormEdition/' + id); };
  }]);
})();