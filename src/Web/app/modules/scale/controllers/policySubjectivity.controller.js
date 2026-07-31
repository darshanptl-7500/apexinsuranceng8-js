(function () {
  'use strict';
  angular.module('apexApp').controller('PolicySubjectivityController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicySubjectivity';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policySubjectivity').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();