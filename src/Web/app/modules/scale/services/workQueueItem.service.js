(function () {
  'use strict';
  angular.module('apexApp').service('WorkQueueItemService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/workQueueItem', { params: p }); };
    this.get = function (id) { return $http.get('/api/workQueueItem/' + id); };
  }]);
})();