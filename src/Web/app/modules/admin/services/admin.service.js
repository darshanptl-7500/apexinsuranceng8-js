(function () {
    'use strict';
    angular.module('apexApp').service('adminService', ['$http', 'ACIP_API', function ($http, ACIP_API) {
        var users = ACIP_API.BASE_URL + '/users';
        var roles = ACIP_API.BASE_URL + '/roles';
        var flags = ACIP_API.BASE_URL + '/feature-flags';
        this.getUsers = function (q, page) {
            return $http.get(users, { params: { q: q, page: page || 1 } }).then(function (r) { return r.data; });
        };
        this.getRoles = function () {
            return $http.get(roles).then(function (r) { return r.data; });
        };
        this.getRolePermissions = function (roleId) {
            return $http.get(roles + '/' + roleId + '/permissions').then(function (r) { return r.data; });
        };
        this.getFeatureFlags = function () {
            return $http.get(flags).then(function (r) { return r.data; });
        };
        this.updateFeatureFlag = function (key, model) {
            return $http.put(flags + '/' + key, model).then(function (r) { return r.data; });
        };
    }]);
})();