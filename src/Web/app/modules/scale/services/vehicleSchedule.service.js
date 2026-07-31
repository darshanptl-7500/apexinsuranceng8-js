(function () {
  'use strict';
  angular.module('apexApp').service('VehicleScheduleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/vehicleSchedule', { params: p }); };
    this.get = function (id) { return $http.get('/api/vehicleSchedule/' + id); };
  }]);
})();