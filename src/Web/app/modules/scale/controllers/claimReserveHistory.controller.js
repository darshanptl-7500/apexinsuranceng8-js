(function () {
  'use strict';
  angular.module('apexApp').controller('ClaimReserveHistoryController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ClaimReserveHistory';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/claimReserveHistory').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();