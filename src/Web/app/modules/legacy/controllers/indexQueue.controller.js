(function () {
    'use strict';
    // HACK (2019): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('IndexQueueController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'indexQueue';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/indexQueue').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();