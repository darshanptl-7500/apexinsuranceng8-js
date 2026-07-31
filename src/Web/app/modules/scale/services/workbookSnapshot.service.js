(function () {
  'use strict';
  angular.module('apexApp').service('WorkbookSnapshotService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/workbookSnapshot', { params: p }); };
    this.get = function (id) { return $http.get('/api/workbookSnapshot/' + id); };
  }]);
})();