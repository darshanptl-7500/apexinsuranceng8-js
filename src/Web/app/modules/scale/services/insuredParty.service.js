(function () {
  'use strict';
  angular.module('apexApp').service('InsuredPartyService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/insuredParty', { params: p }); };
    this.get = function (id) { return $http.get('/api/insuredParty/' + id); };
  }]);
})();