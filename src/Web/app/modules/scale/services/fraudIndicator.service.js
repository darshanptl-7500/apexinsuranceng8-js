(function () {
  'use strict';
  angular.module('apexApp').service('FraudIndicatorService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/fraudIndicator', { params: p }); };
    this.get = function (id) { return $http.get('/api/fraudIndicator/' + id); };
  }]);
})();