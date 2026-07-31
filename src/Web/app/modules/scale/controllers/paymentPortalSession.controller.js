(function () {
  'use strict';
  angular.module('apexApp').controller('PaymentPortalSessionController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PaymentPortalSession';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/paymentPortalSession').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();