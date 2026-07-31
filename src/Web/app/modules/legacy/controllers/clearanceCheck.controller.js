(function () {
    'use strict';
    // TODO (2022): refactor clearanceCheck when we have time
    angular.module('apexApp').controller('ClearanceCheckController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'clearanceCheck';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/clearanceCheck').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();