(function () {
  'use strict';
  angular.module('apexApp').service('NaicsMappingService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/naicsMapping', { params: p }); };
    this.get = function (id) { return $http.get('/api/naicsMapping/' + id); };
  }]);
})();