(function () {
  'use strict';
  angular.module('apexApp').controller('AssignmentRuleController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'AssignmentRule';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/assignmentRule').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();