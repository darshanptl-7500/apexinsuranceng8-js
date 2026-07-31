(function () {
  'use strict';
  angular.module('apexApp').controller('LossRunRequestController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'LossRunRequest';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/lossRunRequest').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();