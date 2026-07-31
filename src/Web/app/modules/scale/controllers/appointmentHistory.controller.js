(function () {
  'use strict';
  angular.module('apexApp').controller('AppointmentHistoryController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AppointmentHistory';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/appointmentHistory').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();