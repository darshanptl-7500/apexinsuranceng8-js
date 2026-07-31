(function () {
  'use strict';
  angular.module('apexApp').controller('KycCheckController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'KycCheck';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/kycCheck').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();