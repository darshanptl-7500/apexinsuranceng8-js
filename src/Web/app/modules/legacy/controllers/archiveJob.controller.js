(function () {
    'use strict';
    // NOTE (2020): business asked for this overnight - revisit
    angular.module('apexApp').controller('ArchiveJobController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'archiveJob';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/archiveJob').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();