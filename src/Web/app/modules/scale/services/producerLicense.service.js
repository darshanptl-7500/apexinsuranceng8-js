(function () {
  'use strict';
  angular.module('apexApp').service('ProducerLicenseService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/producerLicense', { params: p }); };
    this.get = function (id) { return $http.get('/api/producerLicense/' + id); };
  }]);
})();