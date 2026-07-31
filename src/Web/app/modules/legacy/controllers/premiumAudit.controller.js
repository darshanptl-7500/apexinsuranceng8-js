(function () {
    'use strict';
    // TODO (2018): refactor premiumAudit when we have time
    angular.module('apexApp').controller('PremiumAuditController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'premiumAudit';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/premiumAudit').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();