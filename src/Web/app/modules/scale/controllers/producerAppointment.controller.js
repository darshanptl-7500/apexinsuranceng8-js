(function () {
  'use strict';
  angular.module('apexApp').controller('ProducerAppointmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ProducerAppointment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/producerAppointment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();