(function () {
  'use strict';
  angular.module('apexApp').service('SubmissionDocumentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/submissionDocument', { params: p }); };
    this.get = function (id) { return $http.get('/api/submissionDocument/' + id); };
  }]);
})();