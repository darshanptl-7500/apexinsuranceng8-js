(function () {
    'use strict';
    // FIXME (2021): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('KycReviewController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'kycReview';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/kycReview').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();