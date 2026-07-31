(function () {
  'use strict';
  angular.module('apexApp').service('MedicalBillLineService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/medicalBillLine', { params: p }); };
    this.get = function (id) { return $http.get('/api/medicalBillLine/' + id); };
  }]);
})();