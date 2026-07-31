(function () {
  'use strict';
  angular.module('apexApp').service('ReportSubscriptionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/reportSubscription', { params: p }); };
    this.get = function (id) { return $http.get('/api/reportSubscription/' + id); };
  }]);
})();