(function () {
  'use strict';
  angular.module('apexApp').controller('UwDecisionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'UwDecision';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/uwDecision').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();