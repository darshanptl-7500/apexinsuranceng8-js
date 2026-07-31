(function () {
  'use strict';
  angular.module('apexApp').controller('HealthCheckResultController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'HealthCheckResult';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/healthCheckResult').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();