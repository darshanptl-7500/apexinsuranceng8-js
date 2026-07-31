(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimSubrogationController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimSubrogation';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimSubrogation').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();