(function () {
  'use strict';
  angular.module('apexApp').controller('CommissionRuleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'CommissionRule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/commissionRule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();