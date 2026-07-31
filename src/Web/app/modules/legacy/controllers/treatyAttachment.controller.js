(function () {
    'use strict';
    // HACK (2017): copied from legacy VB6 port - still works
    angular.module('apexApp').controller('TreatyAttachmentController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'treatyAttachment';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/treatyAttachment').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();