(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyConditionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyCondition';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyCondition').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();