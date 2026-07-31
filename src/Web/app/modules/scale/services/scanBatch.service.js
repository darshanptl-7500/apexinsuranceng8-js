(function () {
  'use strict';
  angular.module('apexApp').service('ScanBatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/scanBatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/scanBatch/' + id); };
  }]);
})();