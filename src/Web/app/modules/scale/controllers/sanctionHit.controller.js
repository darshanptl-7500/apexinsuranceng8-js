(function () {
  'use strict';
  angular.module('apexApp').controller('SanctionHitController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SanctionHit';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/sanctionHit').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();