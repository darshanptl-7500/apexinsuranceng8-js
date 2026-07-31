(function () {
  'use strict';
  angular.module('apexApp').service('ClaimReserveHistoryService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimReserveHistory', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimReserveHistory/' + id); };
  }]);
})();