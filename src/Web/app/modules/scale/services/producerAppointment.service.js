(function () {
  'use strict';
  angular.module('apexApp').service('ProducerAppointmentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/producerAppointment', { params: p }); };
    this.get = function (id) { return $http.get('/api/producerAppointment/' + id); };
  }]);
})();