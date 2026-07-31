(function () {
  'use strict';
  angular.module('apexApp').controller('ClearanceMatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClearanceMatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/clearanceMatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();