(function () {
  'use strict';
  angular.module('apexApp').controller('LedgerBatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'LedgerBatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/ledgerBatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();