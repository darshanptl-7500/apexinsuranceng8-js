(function () {
    'use strict';
    // DEPRECATED (2018): use new service when UW rewrite lands
    angular.module('apexApp').controller('AgencyOnboardingController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'agencyOnboarding';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/agencyOnboarding').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();