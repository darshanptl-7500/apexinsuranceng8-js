(function () {
  'use strict';
  angular.module('apexApp').controller('InsuredLocationController', ['$scope', '$http', function ($scope, $http) {
    $scope.title = 'InsuredLocation';
    $scope.items = [];
    $scope.load = function () {
      $http.get('/api/insuredLocation').then(function (res) { $scope.items = res.data.items || []; });
    };
    $scope.load();
  }]);
})();