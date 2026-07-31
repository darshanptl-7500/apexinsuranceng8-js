(function () {
  'use strict';
  angular.module('apexApp').controller('CoverageScheduleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CoverageSchedule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/coverageSchedule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();