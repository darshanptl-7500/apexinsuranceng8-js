(function () {
  'use strict';
  angular.module('apexApp').service('BusinessHourService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/businessHour', { params: p }); };
    this.get = function (id) { return $http.get('/api/businessHour/' + id); };
  }]);
})();