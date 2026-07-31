(function () {
  'use strict';
  angular.module('apexApp').controller('PolicyNoteController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'PolicyNote';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/policyNote').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();