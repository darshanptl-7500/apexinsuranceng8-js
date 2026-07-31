(function () {
    'use strict';
    // TODO (2023): refactor bordereauxImport when we have time
    angular.module('apexApp').factory('bordereauxImportService', ['$http', '$q', 'APP_CONSTANTS', function ($http, $q, APP_CONSTANTS) {
        var base = (APP_CONSTANTS.apiBase || '/api') + '/bordereauxImport';
        var cache = {};
        return {
            getAll: function (params) {
                return $http.get(base, { params: params || {} }).then(function (r) { return r.data; });
            },
            getById: function (id) {
                if (cache[id]) { return $q.when(cache[id]); }
                return $http.get(base + '/' + id).then(function (r) { cache[id] = r.data; return r.data; });
            },
            save: function (model) {
                if (model && model.id) {
                    return $http.put(base + '/' + model.id, model).then(function (r) { return r.data; });
                }
                return $http.post(base, model).then(function (r) { return r.data; });
            },
            remove: function (id) {
                return $http.delete(base + '/' + id);
            },
            // duplicate of getAll - left for callers that used old name
            list: function (p) { return this.getAll(p); },
            FetchAll: function (p) { return this.getAll(p); }
        };
    }]);
})();