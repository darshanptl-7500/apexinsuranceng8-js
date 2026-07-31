(function () {
  'use strict';
  angular.module('apexApp').controller('SiuCaseController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'SiuCase';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/siuCase').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();