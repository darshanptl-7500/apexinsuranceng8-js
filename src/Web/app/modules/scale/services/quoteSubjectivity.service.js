(function () {
  'use strict';
  angular.module('apexApp').service('QuoteSubjectivityService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/quoteSubjectivity', { params: p }); };
    this.get = function (id) { return $http.get('/api/quoteSubjectivity/' + id); };
  }]);
})();