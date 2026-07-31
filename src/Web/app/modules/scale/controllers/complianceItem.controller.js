(function () {
  'use strict';
  angular.module('apexApp').controller('ComplianceItemController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ComplianceItem';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/complianceItem').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();