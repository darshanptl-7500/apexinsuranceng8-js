(function () {
  'use strict';
  angular.module('apexApp').controller('ReinsuranceTreatyController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'ReinsuranceTreaty';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/reinsuranceTreaty').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();