(function () {
  'use strict';
  angular.module('apexApp').service('ClaimPartyService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimParty', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimParty/' + id); };
  }]);
})();