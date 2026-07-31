(function () {
  'use strict';
  angular.module('apexApp').service('QuoteOptionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/quoteOption', { params: p }); };
    this.get = function (id) { return $http.get('/api/quoteOption/' + id); };
  }]);
})();