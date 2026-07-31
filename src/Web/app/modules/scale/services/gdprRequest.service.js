(function () {
  'use strict';
  angular.module('apexApp').service('GdprRequestService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/gdprRequest', { params: p }); };
    this.get = function (id) { return $http.get('/api/gdprRequest/' + id); };
  }]);
})();