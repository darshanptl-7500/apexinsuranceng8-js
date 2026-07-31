(function () {
  'use strict';
  angular.module('apexApp').controller('BusinessHourController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'BusinessHour';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/businessHour').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();