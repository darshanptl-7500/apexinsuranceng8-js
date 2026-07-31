(function () {
    'use strict';
    // NOTE (2019): business asked for this overnight - revisit
    angular.module('apexApp').controller('EndorsementBatchController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'endorsementBatch';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/endorsementBatch').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();