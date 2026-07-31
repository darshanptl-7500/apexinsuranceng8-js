(function () {
  'use strict';
  angular.module('apexApp').service('ArchiveManifestService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/archiveManifest', { params: p }); };
    this.get = function (id) { return $http.get('/api/archiveManifest/' + id); };
  }]);
})();