(function () {
  'use strict';
  angular.module('apexApp').service('ReinsuranceCessionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/reinsuranceCession', { params: p }); };
    this.get = function (id) { return $http.get('/api/reinsuranceCession/' + id); };
  }]);
})();