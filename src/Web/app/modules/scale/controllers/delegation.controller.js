(function () {
  'use strict';
  angular.module('apexApp').controller('DelegationController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'Delegation';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/delegation').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();