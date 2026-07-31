(function () {
    'use strict';
    // FIXME (2019): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('InstallmentPlanController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'installmentPlan';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/installmentPlan').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();