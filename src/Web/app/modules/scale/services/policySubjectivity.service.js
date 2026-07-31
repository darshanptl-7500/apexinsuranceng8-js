(function () {
  'use strict';
  angular.module('apexApp').service('PolicySubjectivityService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policySubjectivity', { params: p }); };
    this.get = function (id) { return $http.get('/api/policySubjectivity/' + id); };
  }]);
})();