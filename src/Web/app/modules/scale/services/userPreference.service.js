(function () {
  'use strict';
  angular.module('apexApp').service('UserPreferenceService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/userPreference', { params: p }); };
    this.get = function (id) { return $http.get('/api/userPreference/' + id); };
  }]);
})();