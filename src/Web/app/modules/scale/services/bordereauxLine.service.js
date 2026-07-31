(function () {
  'use strict';
  angular.module('apexApp').service('BordereauxLineService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/bordereauxLine', { params: p }); };
    this.get = function (id) { return $http.get('/api/bordereauxLine/' + id); };
  }]);
})();