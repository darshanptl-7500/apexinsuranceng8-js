(function () {
  'use strict';
  angular.module('apexApp').service('UwDecisionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/uwDecision', { params: p }); };
    this.get = function (id) { return $http.get('/api/uwDecision/' + id); };
  }]);
})();