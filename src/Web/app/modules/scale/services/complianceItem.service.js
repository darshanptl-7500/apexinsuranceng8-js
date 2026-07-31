(function () {
  'use strict';
  angular.module('apexApp').service('ComplianceItemService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/complianceItem', { params: p }); };
    this.get = function (id) { return $http.get('/api/complianceItem/' + id); };
  }]);
})();