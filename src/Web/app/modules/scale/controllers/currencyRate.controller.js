(function () {
  'use strict';
  angular.module('apexApp').controller('CurrencyRateController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CurrencyRate';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/currencyRate').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();