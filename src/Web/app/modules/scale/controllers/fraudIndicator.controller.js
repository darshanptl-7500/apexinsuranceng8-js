(function () {
  'use strict';
  angular.module('apexApp').controller('FraudIndicatorController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'FraudIndicator';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/fraudIndicator').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();