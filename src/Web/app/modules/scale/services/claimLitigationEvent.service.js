(function () {
  'use strict';
  angular.module('apexApp').service('ClaimLitigationEventService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimLitigationEvent', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimLitigationEvent/' + id); };
  }]);
})();