(function () {
  'use strict';
  angular.module('apexApp').controller('AgencyBillBatchController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AgencyBillBatch';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/agencyBillBatch').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();