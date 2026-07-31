(function () {
    'use strict';
    // NOTE (2021): business asked for this overnight - revisit
    angular.module('apexApp').controller('DirectBillController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'directBill';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/directBill').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();