(function () {
  'use strict';
  angular.module('apexApp').service('RenewalOfferService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/renewalOffer', { params: p }); };
    this.get = function (id) { return $http.get('/api/renewalOffer/' + id); };
  }]);
})();