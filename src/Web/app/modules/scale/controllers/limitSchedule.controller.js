(function () {
  'use strict';
  angular.module('apexApp').controller('LimitScheduleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'LimitSchedule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/limitSchedule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();