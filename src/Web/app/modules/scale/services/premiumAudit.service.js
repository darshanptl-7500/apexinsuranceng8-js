(function () {
  'use strict';
  angular.module('apexApp').service('PremiumAuditService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/premiumAudit', { params: p }); };
    this.get = function (id) { return $http.get('/api/premiumAudit/' + id); };
  }]);
})();