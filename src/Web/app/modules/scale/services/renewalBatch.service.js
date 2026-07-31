(function () {
  'use strict';
  angular.module('apexApp').service('RenewalBatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/renewalBatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/renewalBatch/' + id); };
  }]);
})();