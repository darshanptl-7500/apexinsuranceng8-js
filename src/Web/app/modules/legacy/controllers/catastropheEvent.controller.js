(function () {
    'use strict';
    // DEPRECATED (2017): use new service when UW rewrite lands
    angular.module('apexApp').controller('CatastropheEventController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'catastropheEvent';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/catastropheEvent').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();