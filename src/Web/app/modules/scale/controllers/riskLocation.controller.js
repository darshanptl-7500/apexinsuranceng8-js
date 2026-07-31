(function () {
  'use strict';
  angular.module('apexApp').controller('RiskLocationController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RiskLocation';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/riskLocation').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();