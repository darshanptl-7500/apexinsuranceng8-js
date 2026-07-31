(function () {
  'use strict';
  angular.module('apexApp').controller('PremiumFinanceController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PremiumFinance';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/premiumFinance').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();