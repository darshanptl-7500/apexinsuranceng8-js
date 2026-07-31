(function () {
  'use strict';
  angular.module('apexApp').service('WriteOffService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/writeOff', { params: p }); };
    this.get = function (id) { return $http.get('/api/writeOff/' + id); };
  }]);
})();