(function () {
  'use strict';
  angular.module('apexApp').controller('OccupancyClassController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'OccupancyClass';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/occupancyClass').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();