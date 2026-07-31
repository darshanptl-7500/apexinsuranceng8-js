(function () {
  'use strict';
  angular.module('apexApp').service('GlAccountMappingService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/glAccountMapping', { params: p }); };
    this.get = function (id) { return $http.get('/api/glAccountMapping/' + id); };
  }]);
})();