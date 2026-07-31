(function () {
  'use strict';
  angular.module('apexApp').controller('EscalationRuleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'EscalationRule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/escalationRule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();