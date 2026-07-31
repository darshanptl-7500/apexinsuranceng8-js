(function () {
  'use strict';
  angular.module('apexApp').service('ColumnPreferenceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/columnPreference', { params: p }); };
    this.get = function (id) { return $http.get('/api/columnPreference/' + id); };
  }]);
})();