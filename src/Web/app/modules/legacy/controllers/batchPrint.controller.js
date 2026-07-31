(function () {
    'use strict';
    // DEPRECATED (2016): use new service when UW rewrite lands
    angular.module('apexApp').controller('BatchPrintController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'batchPrint';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/batchPrint').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();