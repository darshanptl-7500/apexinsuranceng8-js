(function () {
  'use strict';
  angular.module('apexApp').controller('ManualRateOverrideController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ManualRateOverride';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/manualRateOverride').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();