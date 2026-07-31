(function () {
    'use strict';
    angular.module('apexApp').factory('FetchCust', ['$http', function ($http) {
        return { run: function (id) { return $http.get('/api/customers/' + id).then(function (r) { return r.data; }); } };
    }]);
})();