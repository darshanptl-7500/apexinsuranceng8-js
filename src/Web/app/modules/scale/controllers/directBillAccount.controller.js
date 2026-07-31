(function () {
  'use strict';
  angular.module('apexApp').controller('DirectBillAccountController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'DirectBillAccount';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/directBillAccount').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();