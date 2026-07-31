(function () {
  'use strict';
  angular.module('apexApp').controller('CommissionAdjustmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CommissionAdjustment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/commissionAdjustment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();