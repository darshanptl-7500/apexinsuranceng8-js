(function () {
  'use strict';
  angular.module('apexApp').service('PolicyFormService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyForm', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyForm/' + id); };
  }]);
})();