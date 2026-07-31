(function () {
  'use strict';
  angular.module('apexApp').service('EndorsementLineService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/endorsementLine', { params: p }); };
    this.get = function (id) { return $http.get('/api/endorsementLine/' + id); };
  }]);
})();