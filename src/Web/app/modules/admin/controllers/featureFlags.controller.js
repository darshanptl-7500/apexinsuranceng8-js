(function () {
    'use strict';
    angular.module('apexApp').controller('AdminFeatureFlagsController', ['$scope', 'adminService', function ($scope, adminService) {
        $scope.rows = [];
        $scope.load = function () {
            $scope.loading = true;
            adminService.getFeatureFlags().then(function (data) {
                $scope.rows = data.items || data || [];
            })['finally'](function () { $scope.loading = false; });
        };
        $scope.toggle = function (flag) {
            adminService.updateFeatureFlag(flag.key || flag.Key, { enabled: !flag.enabled }).then($scope.load);
        };
        $scope.load();
    }]);
})();
