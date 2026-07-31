(function () {
  'use strict';
  angular.module('apexApp').service('BuildingLocationService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/buildingLocation', { params: p }); };
    this.get = function (id) { return $http.get('/api/buildingLocation/' + id); };
  }]);
})();