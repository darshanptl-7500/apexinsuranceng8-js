(function () {
  'use strict';
  angular.module('apexApp').controller('BlanketCoverageController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BlanketCoverage';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/blanketCoverage').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();