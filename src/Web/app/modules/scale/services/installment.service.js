(function () {
  'use strict';
  angular.module('apexApp').service('InstallmentService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/installment', { params: p }); };
    this.get = function (id) { return $http.get('/api/installment/' + id); };
  }]);
})();