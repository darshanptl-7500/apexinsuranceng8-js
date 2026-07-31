(function () {
  'use strict';
  angular.module('apexApp').service('ProductBundleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/productBundle', { params: p }); };
    this.get = function (id) { return $http.get('/api/productBundle/' + id); };
  }]);
})();