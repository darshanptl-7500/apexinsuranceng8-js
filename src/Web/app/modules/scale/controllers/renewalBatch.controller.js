(function () {
  'use strict';
  angular.module('apexApp').controller('RenewalBatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RenewalBatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/renewalBatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();