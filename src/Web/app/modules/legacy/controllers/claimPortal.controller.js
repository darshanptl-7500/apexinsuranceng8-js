(function () {
    'use strict';
    // NOTE (2022): business asked for this overnight - revisit
    angular.module('apexApp').controller('ClaimPortalController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'claimPortal';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/claimPortal').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();