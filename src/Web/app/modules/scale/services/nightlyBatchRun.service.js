(function () {
  'use strict';
  angular.module('apexApp').service('NightlyBatchRunService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/nightlyBatchRun', { params: p }); };
    this.get = function (id) { return $http.get('/api/nightlyBatchRun/' + id); };
  }]);
})();