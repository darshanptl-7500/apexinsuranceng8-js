(function () {
    'use strict';
    // DEPRECATED (2020): use new service when UW rewrite lands
    angular.module('apexApp').controller('MidtermAdjustmentController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'midtermAdjustment';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/midtermAdjustment').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();