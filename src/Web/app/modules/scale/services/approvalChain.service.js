(function () {
  'use strict';
  angular.module('apexApp').service('ApprovalChainService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/approvalChain', { params: p }); };
    this.get = function (id) { return $http.get('/api/approvalChain/' + id); };
  }]);
})();