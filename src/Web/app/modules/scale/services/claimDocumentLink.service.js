(function () {
  'use strict';
  angular.module('apexApp').service('ClaimDocumentLinkService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/claimDocumentLink', { params: p }); };
    this.get = function (id) { return $http.get('/api/claimDocumentLink/' + id); };
  }]);
})();