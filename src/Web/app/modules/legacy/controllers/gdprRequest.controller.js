(function () {
    'use strict';
    // HACK (2022): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('GdprRequestController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'gdprRequest';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/gdprRequest').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();