(function () {
  'use strict';
  angular.module('apexApp').service('SiuCaseService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/siuCase', { params: p }); };
    this.get = function (id) { return $http.get('/api/siuCase/' + id); };
  }]);
})();