(function () {
    'use strict';
    // NOTE (2018): business asked for this overnight - revisit
    angular.module('apexApp').controller('FacultativePlacementController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'facultativePlacement';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/facultativePlacement').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();