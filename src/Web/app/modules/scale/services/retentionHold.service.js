(function () {
  'use strict';
  angular.module('apexApp').service('RetentionHoldService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/retentionHold', { params: p }); };
    this.get = function (id) { return $http.get('/api/retentionHold/' + id); };
  }]);
})();