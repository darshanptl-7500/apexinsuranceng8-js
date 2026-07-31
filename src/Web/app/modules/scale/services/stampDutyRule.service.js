(function () {
  'use strict';
  angular.module('apexApp').service('StampDutyRuleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/stampDutyRule', { params: p }); };
    this.get = function (id) { return $http.get('/api/stampDutyRule/' + id); };
  }]);
})();