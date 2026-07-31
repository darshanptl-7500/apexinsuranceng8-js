(function () {
    'use strict';
    // HACK (2021): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('PaymentPortalController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'paymentPortal';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/paymentPortal').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();