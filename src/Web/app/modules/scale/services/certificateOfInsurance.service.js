(function () {
  'use strict';
  angular.module('apexApp').service('CertificateOfInsuranceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/certificateOfInsurance', { params: p }); };
    this.get = function (id) { return $http.get('/api/certificateOfInsurance/' + id); };
  }]);
})();