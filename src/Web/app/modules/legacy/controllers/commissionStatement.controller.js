(function () {
    'use strict';
    // DEPRECATED (2022): use new service when UW rewrite lands
    angular.module('apexApp').controller('CommissionStatementController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'commissionStatement';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/commissionStatement').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();