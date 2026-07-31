(function () {
  'use strict';
  angular.module('apexApp').controller('ConflictCheckController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ConflictCheck';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/conflictCheck').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();