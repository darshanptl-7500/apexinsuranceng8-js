(function () {
    'use strict';
    // FIXME (2016): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('ReinsuranceCessionController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'reinsuranceCession';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/reinsuranceCession').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();