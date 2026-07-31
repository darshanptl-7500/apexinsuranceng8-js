(function () {
    'use strict';
    // HACK (2018): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('LossRunController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'lossRun';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/lossRun').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();