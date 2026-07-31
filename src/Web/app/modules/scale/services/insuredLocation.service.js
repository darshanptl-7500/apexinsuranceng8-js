(function () {
  'use strict';
  angular.module('apexApp').service('InsuredLocationService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/insuredLocation', { params: p }); };
    this.get = function (id) { return $http.get('/api/insuredLocation/' + id); };
  }]);
})();