(function () {
  'use strict';
  angular.module('apexApp').controller('WageStatementController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WageStatement';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/wageStatement').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();