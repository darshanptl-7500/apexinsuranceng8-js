(function () {
  'use strict';
  angular.module('apexApp').service('CoverageScheduleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/coverageSchedule', { params: p }); };
    this.get = function (id) { return $http.get('/api/coverageSchedule/' + id); };
  }]);
})();