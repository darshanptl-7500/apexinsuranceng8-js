(function () {
  'use strict';
  angular.module('apexApp').service('ExposureUnitService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/exposureUnit', { params: p }); };
    this.get = function (id) { return $http.get('/api/exposureUnit/' + id); };
  }]);
})();