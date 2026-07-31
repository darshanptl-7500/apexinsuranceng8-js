(function () {
  'use strict';
  angular.module('apexApp').controller('WriteOffController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'WriteOff';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/writeOff').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();