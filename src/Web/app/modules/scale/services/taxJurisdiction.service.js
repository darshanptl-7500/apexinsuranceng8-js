(function () {
  'use strict';
  angular.module('apexApp').service('TaxJurisdictionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/taxJurisdiction', { params: p }); };
    this.get = function (id) { return $http.get('/api/taxJurisdiction/' + id); };
  }]);
})();