(function () {
  'use strict';
  angular.module('apexApp').service('PolicyExclusionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyExclusion', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyExclusion/' + id); };
  }]);
})();