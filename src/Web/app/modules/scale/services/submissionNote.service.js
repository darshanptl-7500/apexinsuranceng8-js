(function () {
  'use strict';
  angular.module('apexApp').service('SubmissionNoteService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/submissionNote', { params: p }); };
    this.get = function (id) { return $http.get('/api/submissionNote/' + id); };
  }]);
})();