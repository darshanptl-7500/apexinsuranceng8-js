(function () {
  'use strict';
  angular.module('apexApp').service('ClaimPortalUpdateService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimPortalUpdate', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimPortalUpdate/' + id); };
  }]);
})();