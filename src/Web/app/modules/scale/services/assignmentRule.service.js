(function () {
  'use strict';
  angular.module('apexApp').service('AssignmentRuleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/assignmentRule', { params: p }); };
    this.get = function (id) { return $http.get('/api/assignmentRule/' + id); };
  }]);
})();