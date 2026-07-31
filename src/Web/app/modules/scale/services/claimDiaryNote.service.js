(function () {
  'use strict';
  angular.module('apexApp').service('ClaimDiaryNoteService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimDiaryNote', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimDiaryNote/' + id); };
  }]);
})();