(function () {
  'use strict';
  angular.module('apexApp').service('DocumentIndexService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/documentIndex', { params: p }); };
    this.get = function (id) { return $http.get('/api/documentIndex/' + id); };
  }]);
})();