(function () {
  'use strict';
  angular.module('apexApp').service('QuotePortalLinkService', ['$http', function ($http) {
    this.list = function (p) { return $http.get('/api/quotePortalLink', { params: p }); };
    this.get = function (id) { return $http.get('/api/quotePortalLink/' + id); };
  }]);
})();