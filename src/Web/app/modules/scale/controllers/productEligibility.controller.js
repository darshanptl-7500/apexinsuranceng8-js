(function () {
  'use strict';
  angular.module('apexApp').controller('ProductEligibilityController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ProductEligibility';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/productEligibility').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();