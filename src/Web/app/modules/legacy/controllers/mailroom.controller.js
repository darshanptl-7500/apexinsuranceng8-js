(function () {
    'use strict';
    // TODO (2017): refactor mailroom when we have time
    angular.module('apexApp').controller('MailroomController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'mailroom';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/mailroom').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();