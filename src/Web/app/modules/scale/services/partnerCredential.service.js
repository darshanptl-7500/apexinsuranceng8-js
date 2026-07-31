(function () {
  'use strict';
  angular.module('apexApp').service('PartnerCredentialService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/partnerCredential', { params: p }); };
    this.get = function (id) { return $http.get('/api/partnerCredential/' + id); };
  }]);
})();