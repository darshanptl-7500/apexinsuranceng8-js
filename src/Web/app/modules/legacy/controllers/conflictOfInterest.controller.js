(function () {
    'use strict';
    // HACK (2016): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('ConflictOfInterestController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'conflictOfInterest';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/conflictOfInterest').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();