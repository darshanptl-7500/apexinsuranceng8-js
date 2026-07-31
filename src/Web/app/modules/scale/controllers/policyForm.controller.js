(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyFormController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyForm';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyForm').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();