(function () {
  'use strict';
  angular.module('apexApp').controller('RateTableVersionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RateTableVersion';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/rateTableVersion').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();