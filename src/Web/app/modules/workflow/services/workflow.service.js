(function () {
    'use strict';
    angular.module('apexApp').service('workflowService', ['$http', 'ACIP_API', function ($http, ACIP_API) {
        var base = ACIP_API.BASE_URL + '/workflow';
        this.getTasks = function (params) {
            return $http.get(base + '/tasks', { params: params || {} }).then(function (r) { return r.data; });
        };
        this.completeTask = function (id) {
            return $http.post(base + '/tasks/' + id + '/complete').then(function (r) { return r.data; });
        };
        this.getSlaSummary = function () {
            return $http.get(base + '/sla').then(function (r) { return r.data; });
        };
        this.getSlaBreaches = function (page) {
            return $http.get(base + '/sla/breaches', { params: { page: page || 1 } }).then(function (r) { return r.data; });
        };
        this.triggerEscalation = function () {
            return $http.post(base + '/sla/escalate').then(function (r) { return r.data; });
        };
    }]);
})();