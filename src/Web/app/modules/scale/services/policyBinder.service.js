(function () {
  'use strict';
  angular.module('apexApp').service('PolicyBinderService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyBinder', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyBinder/' + id); };
  }]);
})();