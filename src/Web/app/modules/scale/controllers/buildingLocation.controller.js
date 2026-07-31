(function () {
  'use strict';
  angular.module('apexApp').controller('BuildingLocationController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BuildingLocation';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/buildingLocation').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();