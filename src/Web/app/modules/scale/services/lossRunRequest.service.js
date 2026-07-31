(function () {
  'use strict';
  angular.module('apexApp').service('LossRunRequestService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/lossRunRequest', { params: p }); };
    this.get = function (id) { return $http.get('/api/lossRunRequest/' + id); };
  }]);
})();