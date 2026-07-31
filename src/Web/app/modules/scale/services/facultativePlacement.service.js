(function () {
  'use strict';
  angular.module('apexApp').service('FacultativePlacementService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/facultativePlacement', { params: p }); };
    this.get = function (id) { return $http.get('/api/facultativePlacement/' + id); };
  }]);
})();