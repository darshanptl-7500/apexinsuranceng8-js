(function () {
  'use strict';
  angular.module('apexApp').controller('ScanBatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ScanBatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/scanBatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();