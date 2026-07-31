(function () {
    'use strict';
    // FIXME (2017): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('CertificateIssuanceController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'certificateIssuance';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/certificateIssuance').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();