(function () {
  'use strict';
  angular.module('apexApp').service('ClearanceMatchService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/clearanceMatch', { params: p }); };
    this.get = function (id) { return $http.get('/api/clearanceMatch/' + id); };
  }]);
})();