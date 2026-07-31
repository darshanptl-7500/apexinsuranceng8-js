(function () {
  'use strict';
  angular.module('apexApp').service('DelegationService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/delegation', { params: p }); };
    this.get = function (id) { return $http.get('/api/delegation/' + id); };
  }]);
})();