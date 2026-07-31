(function () {
  'use strict';
  angular.module('apexApp').service('DataExportJobService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/dataExportJob', { params: p }); };
    this.get = function (id) { return $http.get('/api/dataExportJob/' + id); };
  }]);
})();