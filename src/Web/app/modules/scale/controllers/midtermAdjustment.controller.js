(function () {
  'use strict';
  angular.module('apexApp').controller('MidtermAdjustmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'MidtermAdjustment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/midtermAdjustment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();