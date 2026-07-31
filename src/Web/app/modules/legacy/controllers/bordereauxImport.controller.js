(function () {
    'use strict';
    // TODO (2023): refactor bordereauxImport when we have time
    angular.module('apexApp').controller('BordereauxImportController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'bordereauxImport';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/bordereauxImport').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();