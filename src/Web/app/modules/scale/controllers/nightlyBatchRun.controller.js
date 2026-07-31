(function () {
  'use strict';
  angular.module('apexApp').controller('NightlyBatchRunController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'NightlyBatchRun';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/nightlyBatchRun').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();