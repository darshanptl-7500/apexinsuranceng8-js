(function () {
  'use strict';
  angular.module('apexApp').service('SanctionHitService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/sanctionHit', { params: p }); };
    this.get = function (id) { return $http.get('/api/sanctionHit/' + id); };
  }]);
})();