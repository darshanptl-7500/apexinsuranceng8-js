(function () {
  'use strict';
  angular.module('apexApp').service('CancellationNoticeService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/cancellationNotice', { params: p }); };
    this.get = function (id) { return $http.get('/api/cancellationNotice/' + id); };
  }]);
})();