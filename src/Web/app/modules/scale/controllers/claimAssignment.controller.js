(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimAssignmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimAssignment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimAssignment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();