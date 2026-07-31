(function () {
  'use strict';
  angular.module('apexApp').service('AppointmentHistoryService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/appointmentHistory', { params: p }); };
    this.get = function (id) { return $http.get('/api/appointmentHistory/' + id); };
  }]);
})();