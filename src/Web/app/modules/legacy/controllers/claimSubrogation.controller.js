(function () {
    'use strict';
    // TODO (2021): refactor claimSubrogation when we have time
    angular.module('apexApp').controller('ClaimSubrogationController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'claimSubrogation';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/claimSubrogation').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();