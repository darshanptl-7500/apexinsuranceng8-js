(function () {
  'use strict';
  angular.module('apexApp').service('MailroomItemService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/mailroomItem', { params: p }); };
    this.get = function (id) { return $http.get('/api/mailroomItem/' + id); };
  }]);
})();