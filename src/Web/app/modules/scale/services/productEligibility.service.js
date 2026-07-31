(function () {
  'use strict';
  angular.module('apexApp').service('ProductEligibilityService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/productEligibility', { params: p }); };
    this.get = function (id) { return $http.get('/api/productEligibility/' + id); };
  }]);
})();