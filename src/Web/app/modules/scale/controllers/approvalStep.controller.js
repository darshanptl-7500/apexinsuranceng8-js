(function () {
  'use strict';
  angular.module('apexApp').controller('ApprovalStepController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ApprovalStep';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/approvalStep').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();