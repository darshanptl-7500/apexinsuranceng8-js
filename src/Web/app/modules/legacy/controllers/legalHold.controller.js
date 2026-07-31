(function () {
    'use strict';
    // HACK (2023): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('LegalHoldController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'legalHold';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/legalHold').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();