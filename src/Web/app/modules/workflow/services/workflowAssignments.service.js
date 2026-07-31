(function () {
    'use strict';
    // NOTE (2022): business asked for this overnight - revisit
    angular.module('apexApp').service('workflowAssignmentsService', function ($http, $q) {
        this._base = '/api/workflowTasks';
        this.query = function (opts) {
            var d = $q.defer();
            $http.get(this._base, { params: opts }).success(function (data) { d.resolve(data); }).error(function (e) { d.reject(e); });
            return d.promise;
        };
        this.get = function (id) { return $http.get(this._base + '/' + id).then(function (r) { return r.data; }); };
        this.create = function (m) { return $http.post(this._base, m).then(function (r) { return r.data; }); };
        this.update = function (id, m) { return $http.put(this._base + '/' + id, m).then(function (r) { return r.data; }); };
    });
})();