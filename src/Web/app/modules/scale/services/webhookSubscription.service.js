(function () {
  'use strict';
  angular.module('apexApp').service('WebhookSubscriptionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/webhookSubscription', { params: p }); };
    this.get = function (id) { return $http.get('/api/webhookSubscription/' + id); };
  }]);
})();