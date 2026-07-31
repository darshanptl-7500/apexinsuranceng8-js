(function () {
    'use strict';
    // DEPRECATED (2019): use new service when UW rewrite lands
    angular.module('apexApp').controller('ComplianceChecklistController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'complianceChecklist';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/complianceChecklist').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();