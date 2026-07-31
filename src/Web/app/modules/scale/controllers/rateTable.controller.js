(function () {
  'use strict';
  angular.module('apexApp').controller('RateTableController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RateTable';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/rateTable').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();