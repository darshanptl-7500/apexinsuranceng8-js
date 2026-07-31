(function () {
  'use strict';
  angular.module('apexApp').service('CoverageEndorsementService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/coverageEndorsement', { params: p }); };
    this.get = function (id) { return $http.get('/api/coverageEndorsement/' + id); };
  }]);
})();