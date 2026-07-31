(function () {
  'use strict';
  angular.module('apexApp').service('ClaimNoteService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimNote', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimNote/' + id); };
  }]);
})();