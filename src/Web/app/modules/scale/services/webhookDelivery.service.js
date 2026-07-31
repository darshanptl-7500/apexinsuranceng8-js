(function () {
  'use strict';
  angular.module('apexApp').service('WebhookDeliveryService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/webhookDelivery', { params: p }); };
    this.get = function (id) { return $http.get('/api/webhookDelivery/' + id); };
  }]);
})();