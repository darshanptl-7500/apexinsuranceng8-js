(function () {
    'use strict';
    // FIXME (2018): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('ScanQueueController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'scanQueue';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/scanQueue').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();