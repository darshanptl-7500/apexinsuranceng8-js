(function () {
    'use strict';
    // HACK (2020): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('AgencyBillController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'agencyBill';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/agencyBill').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();