(function () {
  'use strict';
  angular.module('apexApp').service('ReportDefinitionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/reportDefinition', { params: p }); };
    this.get = function (id) { return $http.get('/api/reportDefinition/' + id); };
  }]);
})();