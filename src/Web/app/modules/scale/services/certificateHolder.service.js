(function () {
  'use strict';
  angular.module('apexApp').service('CertificateHolderService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/certificateHolder', { params: p }); };
    this.get = function (id) { return $http.get('/api/certificateHolder/' + id); };
  }]);
})();