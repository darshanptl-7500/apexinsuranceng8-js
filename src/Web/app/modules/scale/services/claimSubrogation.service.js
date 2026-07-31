(function () {
  'use strict';
  angular.module('apexApp').service('ClaimSubrogationService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimSubrogation', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimSubrogation/' + id); };
  }]);
})();