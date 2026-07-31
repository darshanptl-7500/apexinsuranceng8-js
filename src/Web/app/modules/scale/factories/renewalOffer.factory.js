(function () {
  'use strict';
  angular.module('apexApp').factory('RenewalOfferFactory', ['$http', '$q', function ($http, $q) {
    return {
      query: function (params) {
        var d = $q.defer();
        $http.get('/api/renewalOffer', { params: params }).then(function (r) { d.resolve(r.data); }, d.reject);
        return d.promise;
      }
    };
  }]);
})();