(function () {
  'use strict';
  angular.module('apexApp').controller('ApprovalChainController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ApprovalChain';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/approvalChain').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();