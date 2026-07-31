(function () {
  'use strict';
  angular.module('apexApp').service('SmsTemplateService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/smsTemplate', { params: p }); };
    this.get = function (id) { return $http.get('/api/smsTemplate/' + id); };
  }]);
})();