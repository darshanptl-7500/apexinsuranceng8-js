(function () {
  'use strict';
  angular.module('apexApp').service('ReferralRuleService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/referralRule', { params: p }); };
    this.get = function (id) { return $http.get('/api/referralRule/' + id); };
  }]);
})();