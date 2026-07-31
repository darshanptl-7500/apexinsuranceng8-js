(function () {
  'use strict';
  angular.module('apexApp').service('WorkQueueDefinitionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/workQueueDefinition', { params: p }); };
    this.get = function (id) { return $http.get('/api/workQueueDefinition/' + id); };
  }]);
})();