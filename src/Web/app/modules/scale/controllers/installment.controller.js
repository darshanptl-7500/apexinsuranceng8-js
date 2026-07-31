(function () {
  'use strict';
  angular.module('apexApp').controller('InstallmentController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'Installment';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/installment').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();