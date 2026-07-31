(function () {
  'use strict';
  angular.module('apexApp').controller('ScheduleItemController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ScheduleItem';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/scheduleItem').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();