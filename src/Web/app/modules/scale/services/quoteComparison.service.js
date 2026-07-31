(function () {
  'use strict';
  angular.module('apexApp').service('QuoteComparisonService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/quoteComparison', { params: p }); };
    this.get = function (id) { return $http.get('/api/quoteComparison/' + id); };
  }]);
})();