(function () {
  'use strict';
  angular.module('apexApp').controller('StampDutyRuleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'StampDutyRule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/stampDutyRule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();