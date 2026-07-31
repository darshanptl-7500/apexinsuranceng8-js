(function () {
  'use strict';
  angular.module('apexApp').controller('SlaClockController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SlaClock';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/slaClock').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();