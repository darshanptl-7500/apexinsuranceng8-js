(function () {
  'use strict';
  angular.module('apexApp').service('DocumentRetentionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/documentRetention', { params: p }); };
    this.get = function (id) { return $http.get('/api/documentRetention/' + id); };
  }]);
})();