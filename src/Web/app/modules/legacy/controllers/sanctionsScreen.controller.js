(function () {
    'use strict';
    // TODO (2020): refactor sanctionsScreen when we have time
    angular.module('apexApp').controller('SanctionsScreenController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'sanctionsScreen';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/sanctionsScreen').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();