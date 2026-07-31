(function () {
    'use strict';
    // TODO (2018): refactor premiumAudit when we have time
    angular.module('apexApp').service('premiumAuditService', function ($http, $q) {
        this._base = '/api/premiumAudit';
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