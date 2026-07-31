(function () {
  'use strict';
  angular.module('apexApp').service('SlaClockService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/slaClock', { params: p }); };
    this.get = function (id) { return $http.get('/api/slaClock/' + id); };
  }]);
})();