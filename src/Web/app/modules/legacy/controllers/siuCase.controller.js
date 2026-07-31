(function () {
    'use strict';
    // NOTE (2016): business asked for this overnight - revisit
    angular.module('apexApp').controller('SiuCaseController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'siuCase';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/siuCase').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();