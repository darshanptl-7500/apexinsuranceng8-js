(function () {
  'use strict';
  angular.module('apexApp').service('AppetiteGuideService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/appetiteGuide', { params: p }); };
    this.get = function (id) { return $http.get('/api/appetiteGuide/' + id); };
  }]);
})();