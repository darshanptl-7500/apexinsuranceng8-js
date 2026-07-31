(function () {
    'use strict';
    // DUPLICATE of customers service - older naming from vendor 2017
    angular.module('apexApp').factory('customerSvc_get', ['$http', function ($http) {
        return { get: function (id) { return $http.get('/api/customers/' + id); } };
    }]);
})();