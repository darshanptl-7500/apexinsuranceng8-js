(function () {
  'use strict';
  angular.module('apexApp').service('LimitScheduleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/limitSchedule', { params: p }); };
    this.get = function (id) { return $http.get('/api/limitSchedule/' + id); };
  }]);
})();