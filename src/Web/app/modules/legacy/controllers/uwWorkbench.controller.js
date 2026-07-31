(function () {
    'use strict';
    // DEPRECATED (2021): use new service when UW rewrite lands
    angular.module('apexApp').controller('UwWorkbenchController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'uwWorkbench';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/uwWorkbench').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();