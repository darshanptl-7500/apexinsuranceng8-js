(function () {
  'use strict';
  angular.module('apexApp').controller('GdprRequestController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'GdprRequest';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/gdprRequest').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();