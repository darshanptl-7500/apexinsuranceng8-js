(function () {
  'use strict';
  angular.module('apexApp').service('ApprovalStepService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/approvalStep', { params: p }); };
    this.get = function (id) { return $http.get('/api/approvalStep/' + id); };
  }]);
})();