(function () {
  'use strict';
  angular.module('apexApp').controller('FacultativePlacementController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'FacultativePlacement';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/facultativePlacement').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();