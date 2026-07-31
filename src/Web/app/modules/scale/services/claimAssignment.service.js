(function () {
  'use strict';
  angular.module('apexApp').service('ClaimAssignmentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimAssignment', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimAssignment/' + id); };
  }]);
})();