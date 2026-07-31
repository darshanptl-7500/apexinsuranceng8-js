(function () {
  'use strict';
  angular.module('apexApp').controller('BusinessInterruptionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BusinessInterruption';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/businessInterruption').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();