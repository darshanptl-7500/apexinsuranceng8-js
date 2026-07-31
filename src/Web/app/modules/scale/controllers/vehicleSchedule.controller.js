(function () {
  'use strict';
  angular.module('apexApp').controller('VehicleScheduleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'VehicleSchedule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/vehicleSchedule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();