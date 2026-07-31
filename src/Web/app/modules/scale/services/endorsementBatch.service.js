(function () {
  'use strict';
  angular.module('apexApp').service('EndorsementBatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/endorsementBatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/endorsementBatch/' + id); };
  }]);
})();