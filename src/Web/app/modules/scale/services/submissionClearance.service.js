(function () {
  'use strict';
  angular.module('apexApp').service('SubmissionClearanceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/submissionClearance', { params: p }); };
    this.get = function (id) { return $http.get('/api/submissionClearance/' + id); };
  }]);
})();