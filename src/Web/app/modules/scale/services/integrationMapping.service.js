(function () {
  'use strict';
  angular.module('apexApp').service('IntegrationMappingService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/integrationMapping', { params: p }); };
    this.get = function (id) { return $http.get('/api/integrationMapping/' + id); };
  }]);
})();