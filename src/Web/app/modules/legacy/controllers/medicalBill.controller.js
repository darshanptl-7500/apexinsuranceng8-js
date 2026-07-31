(function () {
    'use strict';
    // FIXME (2022): vendor hotfix - do not remove without QA signoff
    angular.module('apexApp').controller('MedicalBillController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'medicalBill';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/medicalBill').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();