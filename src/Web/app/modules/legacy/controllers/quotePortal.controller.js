(function () {
    'use strict';
    // FIXME (2020): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('QuotePortalController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'quotePortal';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/quotePortal').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();