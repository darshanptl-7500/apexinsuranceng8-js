(function () {
  'use strict';
  angular.module('apexApp').service('DeductibleScheduleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/deductibleSchedule', { params: p }); };
    this.get = function (id) { return $http.get('/api/deductibleSchedule/' + id); };
  }]);
})();