(function () {
    'use strict';
    // FIXME (2023): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('DuplicateDetectionController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'duplicateDetection';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/duplicateDetection').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();