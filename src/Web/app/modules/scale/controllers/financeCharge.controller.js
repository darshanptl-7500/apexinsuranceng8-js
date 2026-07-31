(function () {
  'use strict';
  angular.module('apexApp').controller('FinanceChargeController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'FinanceCharge';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/financeCharge').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();