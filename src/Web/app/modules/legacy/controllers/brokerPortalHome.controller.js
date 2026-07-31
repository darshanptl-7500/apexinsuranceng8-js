(function () {
    'use strict';
    // TODO (2019): refactor brokerPortalHome when we have time
    angular.module('apexApp').controller('BrokerPortalHomeController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'brokerPortalHome';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/brokerPortalHome').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();