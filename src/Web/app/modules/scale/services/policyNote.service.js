(function () {
  'use strict';
  angular.module('apexApp').service('PolicyNoteService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/policyNote', { params: p }); };
    this.get = function (id) { return $http.get('/api/policyNote/' + id); };
  }]);
})();