(function () {
  'use strict';
  angular.module('apexApp').controller('CoverageEndorsementController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CoverageEndorsement';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/coverageEndorsement').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();