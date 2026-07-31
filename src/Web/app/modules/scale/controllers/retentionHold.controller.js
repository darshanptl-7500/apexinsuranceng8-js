(function () {
  'use strict';
  angular.module('apexApp').controller('RetentionHoldController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'RetentionHold';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/retentionHold').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();