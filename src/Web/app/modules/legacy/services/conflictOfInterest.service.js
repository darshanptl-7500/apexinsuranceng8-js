(function () {
    'use strict';
    // HACK (2016): copied from legacy VB6 port - still works
    angular.module('apexApp').service('conflictOfInterestService', function ($http, $q) {
        this._base = '/api/conflictOfInterest';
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