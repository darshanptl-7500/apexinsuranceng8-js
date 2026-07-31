(function () {
  'use strict';
  angular.module('apexApp').service('UwNoteService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/uwNote', { params: p }); };
    this.get = function (id) { return $http.get('/api/uwNote/' + id); };
  }]);
})();