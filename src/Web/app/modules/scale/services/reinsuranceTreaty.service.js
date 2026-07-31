(function () {
  'use strict';
  angular.module('apexApp').service('ReinsuranceTreatyService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/reinsuranceTreaty', { params: p }); };
    this.get = function (id) { return $http.get('/api/reinsuranceTreaty/' + id); };
  }]);
})();