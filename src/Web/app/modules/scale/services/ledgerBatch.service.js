(function () {
  'use strict';
  angular.module('apexApp').service('LedgerBatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/ledgerBatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/ledgerBatch/' + id); };
  }]);
})();