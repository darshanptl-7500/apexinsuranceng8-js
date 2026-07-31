(function () {
  'use strict';
  angular.module('apexApp').service('ClaimChecklistService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimChecklist', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimChecklist/' + id); };
  }]);
})();