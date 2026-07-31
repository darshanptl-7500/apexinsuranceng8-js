(function () {
  'use strict';
  angular.module('apexApp').service('CatastropheCodeService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/catastropheCode', { params: p }); };
    this.get = function (id) { return $http.get('/api/catastropheCode/' + id); };
  }]);
})();