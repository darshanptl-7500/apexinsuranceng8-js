(function () {
  'use strict';
  angular.module('apexApp').controller('PaymentPlanController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PaymentPlan';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/paymentPlan').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();