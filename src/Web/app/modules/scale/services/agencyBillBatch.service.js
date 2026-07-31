(function () {
  'use strict';
  angular.module('apexApp').service('AgencyBillBatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/agencyBillBatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/agencyBillBatch/' + id); };
  }]);
})();