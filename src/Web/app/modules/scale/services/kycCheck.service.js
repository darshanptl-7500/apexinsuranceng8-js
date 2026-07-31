(function () {
  'use strict';
  angular.module('apexApp').service('KycCheckService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/kycCheck', { params: p }); };
    this.get = function (id) { return $http.get('/api/kycCheck/' + id); };
  }]);
})();