(function () {
  'use strict';
  angular.module('apexApp').controller('HazardScoreController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'HazardScore';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/hazardScore').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();