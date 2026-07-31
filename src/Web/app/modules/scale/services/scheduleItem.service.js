(function () {
  'use strict';
  angular.module('apexApp').service('ScheduleItemService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/scheduleItem', { params: p }); };
    this.get = function (id) { return $http.get('/api/scheduleItem/' + id); };
  }]);
})();