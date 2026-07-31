(function () {
  'use strict';
  angular.module('apexApp').service('BrokerPortalMessageService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/brokerPortalMessage', { params: p }); };
    this.get = function (id) { return $http.get('/api/brokerPortalMessage/' + id); };
  }]);
})();