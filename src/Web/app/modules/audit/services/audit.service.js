(function () {
    'use strict';
    angular.module('apexApp').service('auditService', ['$http', 'ACIP_API', function ($http, ACIP_API) {
        var base = ACIP_API.BASE_URL + '/audit';
        this.getEvents = function (params) {
            return $http.get(base + '/events', { params: params || {} }).then(function (r) { return r.data; });
        };
        this.getLoginHistory = function (userId, page) {
            return $http.get(base + '/login-history', { params: { userId: userId, page: page || 1 } }).then(function (r) { return r.data; });
        };
    }]);
})();