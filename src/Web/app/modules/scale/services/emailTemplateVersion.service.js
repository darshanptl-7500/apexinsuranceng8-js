(function () {
  'use strict';
  angular.module('apexApp').service('EmailTemplateVersionService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/emailTemplateVersion', { params: p }); };
    this.get = function (id) { return $http.get('/api/emailTemplateVersion/' + id); };
  }]);
})();