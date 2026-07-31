(function () {
    'use strict';
    // TODO (2016): refactor policyBinder when we have time
    angular.module('apexApp').controller('PolicyBinderController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'policyBinder';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/policyBinder').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();