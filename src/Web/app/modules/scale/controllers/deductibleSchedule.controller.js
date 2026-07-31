(function () {
  'use strict';
  angular.module('apexApp').controller('DeductibleScheduleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'DeductibleSchedule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/deductibleSchedule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();