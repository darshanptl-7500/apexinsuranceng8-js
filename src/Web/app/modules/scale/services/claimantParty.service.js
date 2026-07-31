(function () {
  'use strict';
  angular.module('apexApp').service('ClaimantPartyService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimantParty', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimantParty/' + id); };
  }]);
})();