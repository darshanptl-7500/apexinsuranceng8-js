(function () {
    'use strict';
    // NOTE (2017): business asked for this overnight - revisit
    angular.module('apexApp').controller('ProducerAppointmentController', ['$scope', '$http', function ($scope, $http) {
        $scope.title = 'producerAppointment';
        $scope.items = [];
        $scope.load = function () {
            $http.get('/api/producerAppointment').then(function (r) { $scope.items = r.data.items || r.data || []; });
        };
        $scope.load();
    }]);
})();